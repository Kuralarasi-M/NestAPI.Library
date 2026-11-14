using System.Net.Http.Json;
using System.Text.Json;
using LibraryApp.Data;
using LibraryApp.Feature.EnglishLearning.DTOs;
using LibraryApp.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Feature.EnglishLearning.Services
{
    public interface IDailyWordService
    {
        Task<DailyBatchResponseDto> GetOrGenerateTodayBatchAsync(Guid? userId = null);
        Task<bool> MarkWordAsLearnedAsync(Guid userId, int wordId);
    }

    public class DailyWordService : IDailyWordService
    {
        private readonly AppDBContext _context;
        private readonly HttpClient _httpClient;
        private readonly ILogger<DailyWordService> _logger;

        private static readonly string[] FallbackCuratedPool = new[]
        {
            "resilient", "curious", "eloquent", "persistent", "benevolent",
            "meticulous", "gratitude", "courage", "serenity", "empathy",
            "profound", "diligent", "luminous", "tranquil", "optimistic",
            "vibrant", "tenacious", "patience", "inspire", "solace"
        };

        public DailyWordService(AppDBContext context, HttpClient httpClient, ILogger<DailyWordService> logger)
        {
            _context = context;
            _httpClient = httpClient;
            _logger = logger;
        }

        private DateOnly GetTodayKolkataDate()
        {
            var kolkataTz = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
            var nowKolkata = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, kolkataTz);
            return DateOnly.FromDateTime(nowKolkata);
        }

        public async Task<DailyBatchResponseDto> GetOrGenerateTodayBatchAsync(Guid? userId = null)
        {
            var today = GetTodayKolkataDate();

            // 1. Check if today's batch is already published in Supabase PostgreSQL
            var existingBatch = await _context.DailyWordBatches
                .Include(b => b.Items)
                    .ThenInclude(i => i.VocabularyWord)
                .FirstOrDefaultAsync(b => b.ContentDate == today && b.Timezone == "Asia/Kolkata" && b.Status == "Published");

            if (existingBatch != null && existingBatch.Items.Count >= 5)
            {
                return await FormatBatchResponse(existingBatch, userId);
            }

            // 2. Generate new batch using Step 1 (Random word candidates) -> Step 2 (Dictionary API) -> Step 3 & 4 (Validate and Save to Supabase)
            var newBatch = await GenerateAndPublishBatchAsync(today);
            return await FormatBatchResponse(newBatch, userId);
        }

        private async Task<DailyWordBatch> GenerateAndPublishBatchAsync(DateOnly date)
        {
            _logger.LogInformation("Generating Daily 5 Words for {Date}...", date);

            var candidatePool = await FetchCandidateWordsAsync();
            var validWords = new List<VocabularyWord>();

            foreach (var candidate in candidatePool)
            {
                if (validWords.Count >= 5) break;

                // Check if already in DB
                var existingWord = await _context.VocabularyWords.FirstOrDefaultAsync(w => w.Word.ToLower() == candidate.ToLower());
                if (existingWord != null && !string.IsNullOrWhiteSpace(existingWord.Meaning))
                {
                    if (!validWords.Any(w => w.Id == existingWord.Id))
                    {
                        validWords.Add(existingWord);
                    }
                    continue;
                }

                // Step 2: Fetch details from Dictionary API
                var wordEntity = await FetchFromDictionaryApiAsync(candidate);
                if (wordEntity != null)
                {
                    await _context.VocabularyWords.AddAsync(wordEntity);
                    await _context.SaveChangesAsync();
                    validWords.Add(wordEntity);
                }
            }

            // Fallback safety: If external APIs failed or fewer than 5 returned, fill with Curated Pool
            if (validWords.Count < 5)
            {
                foreach (var fallback in FallbackCuratedPool)
                {
                    if (validWords.Count >= 5) break;
                    if (validWords.Any(w => w.Word.Equals(fallback, StringComparison.OrdinalIgnoreCase))) continue;

                    var entity = await _context.VocabularyWords.FirstOrDefaultAsync(w => w.Word == fallback)
                        ?? await FetchFromDictionaryApiAsync(fallback);

                    if (entity != null)
                    {
                        if (entity.Id == 0)
                        {
                            await _context.VocabularyWords.AddAsync(entity);
                            await _context.SaveChangesAsync();
                        }
                        validWords.Add(entity);
                    }
                }
            }

            // Step 4: Save DailyWordBatch to Supabase PostgreSQL atomically
            var batch = new DailyWordBatch
            {
                ContentDate = date,
                Timezone = "Asia/Kolkata",
                Status = "Published",
                CreatedAt = DateTime.UtcNow,
                PublishedAt = DateTime.UtcNow,
            };

            for (int i = 0; i < Math.Min(5, validWords.Count); i++)
            {
                batch.Items.Add(new DailyWordBatchItem
                {
                    VocabularyWord = validWords[i],
                    DisplayOrder = i + 1
                });
            }

            await _context.DailyWordBatches.AddAsync(batch);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully published Daily 5 Words batch #{BatchId} for {Date}.", batch.Id, date);
            return batch;
        }

        private async Task<List<string>> FetchCandidateWordsAsync()
        {
            var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Try Primary Candidates API (Random Word Heroku / Datamuse)
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var randomWords = await _httpClient.GetFromJsonAsync<List<string>>(
                    "https://random-word-api.herokuapp.com/word?number=15", cts.Token);

                if (randomWords != null)
                {
                    foreach (var w in randomWords.Where(w => w.Length >= 4 && w.Length <= 10 && w.All(char.IsLetter)))
                    {
                        candidates.Add(w.ToLower());
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Random Word API lookup failed: {Message}", ex.Message);
            }

            // 2. Try Datamuse as high-quality secondary candidate source
            if (candidates.Count < 10)
            {
                try
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    var datamuseItems = await _httpClient.GetFromJsonAsync<List<DatamuseResult>>(
                        "https://api.datamuse.com/words?sp=??????&max=15", cts.Token);

                    if (datamuseItems != null)
                    {
                        foreach (var item in datamuseItems)
                        {
                            if (!string.IsNullOrWhiteSpace(item.Word) && item.Word.All(char.IsLetter))
                            {
                                candidates.Add(item.Word.ToLower());
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Datamuse candidate lookup failed: {Message}", ex.Message);
                }
            }

            // 3. Guarantee candidates using fallback pool
            foreach (var fb in FallbackCuratedPool)
            {
                candidates.Add(fb);
            }

            return candidates.ToList();
        }

        private async Task<VocabularyWord?> FetchFromDictionaryApiAsync(string word)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(6));
                var url = $"https://api.dictionaryapi.dev/api/v2/entries/en/{Uri.EscapeDataString(word.ToLower())}";
                var entries = await _httpClient.GetFromJsonAsync<List<DictionaryEntryDto>>(url, cts.Token);

                if (entries == null || entries.Count == 0) return null;

                var entry = entries[0];
                var meaning = entry.Meanings?.FirstOrDefault();
                var definition = meaning?.Definitions?.FirstOrDefault();

                if (definition == null || string.IsNullOrWhiteSpace(definition.Definition))
                {
                    return null;
                }

                // Look for phonetic audio URL
                var audio = entry.Phonetics?.FirstOrDefault(p => !string.IsNullOrEmpty(p.Audio))?.Audio;
                var phonetic = entry.Phonetic ?? entry.Phonetics?.FirstOrDefault(p => !string.IsNullOrEmpty(p.Text))?.Text;

                return new VocabularyWord
                {
                    Word = word.Trim().ToLower(),
                    PartOfSpeech = meaning?.PartOfSpeech ?? "Noun",
                    Meaning = definition.Definition.Trim(),
                    ExampleSentence = definition.Example?.Trim(),
                    Phonetic = phonetic,
                    AudioUrl = audio,
                    Difficulty = word.Length > 8 ? "Advanced" : word.Length > 5 ? "Intermediate" : "Beginner",
                    Source = "FreeDictionaryAPI",
                    FetchedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Dictionary API lookup for '{Word}' returned no entry or error: {Message}", word, ex.Message);
                return null;
            }
        }

        private async Task<DailyBatchResponseDto> FormatBatchResponse(DailyWordBatch batch, Guid? userId)
        {
            var learnedIds = new HashSet<int>();
            if (userId.HasValue)
            {
                learnedIds = (await _context.UserLearnedWords
                    .Where(u => u.UserId == userId.Value && u.Status == "Learned")
                    .Select(u => u.VocabularyWordId)
                    .ToListAsync())
                    .ToHashSet();
            }

            var words = batch.Items
                .OrderBy(i => i.DisplayOrder)
                .Select(i => new DailyWordDto
                {
                    Id = i.VocabularyWord.Id,
                    Order = i.DisplayOrder,
                    Word = char.ToUpper(i.VocabularyWord.Word[0]) + i.VocabularyWord.Word.Substring(1),
                    PartOfSpeech = i.VocabularyWord.PartOfSpeech,
                    Meaning = i.VocabularyWord.Meaning,
                    ExampleSentence = i.VocabularyWord.ExampleSentence,
                    Phonetic = i.VocabularyWord.Phonetic,
                    AudioUrl = i.VocabularyWord.AudioUrl,
                    Difficulty = i.VocabularyWord.Difficulty,
                    IsLearned = learnedIds.Contains(i.VocabularyWord.Id)
                })
                .ToList();

            return new DailyBatchResponseDto
            {
                Date = batch.ContentDate,
                Timezone = batch.Timezone,
                Words = words
            };
        }

        public async Task<bool> MarkWordAsLearnedAsync(Guid userId, int wordId)
        {
            var existing = await _context.UserLearnedWords.FirstOrDefaultAsync(u => u.UserId == userId && u.VocabularyWordId == wordId);
            if (existing != null)
            {
                existing.Status = "Learned";
                existing.LearnedAt = DateTime.UtcNow;
            }
            else
            {
                await _context.UserLearnedWords.AddAsync(new UserLearnedWord
                {
                    UserId = userId,
                    VocabularyWordId = wordId,
                    Status = "Learned",
                    FirstSeenAt = DateTime.UtcNow,
                    LearnedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            return true;
        }

        private class DatamuseResult
        {
            public string? Word { get; set; }
        }
    }
}
