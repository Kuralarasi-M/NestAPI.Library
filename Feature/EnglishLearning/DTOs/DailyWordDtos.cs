using System.Text.Json.Serialization;

namespace LibraryApp.Feature.EnglishLearning.DTOs
{
    public class DictionaryEntryDto
    {
        [JsonPropertyName("word")]
        public string? Word { get; set; }

        [JsonPropertyName("phonetic")]
        public string? Phonetic { get; set; }

        [JsonPropertyName("phonetics")]
        public List<DictionaryPhoneticDto>? Phonetics { get; set; }

        [JsonPropertyName("meanings")]
        public List<DictionaryMeaningDto>? Meanings { get; set; }
    }

    public class DictionaryPhoneticDto
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("audio")]
        public string? Audio { get; set; }
    }

    public class DictionaryMeaningDto
    {
        [JsonPropertyName("partOfSpeech")]
        public string? PartOfSpeech { get; set; }

        [JsonPropertyName("definitions")]
        public List<DictionaryDefinitionDto>? Definitions { get; set; }
    }

    public class DictionaryDefinitionDto
    {
        [JsonPropertyName("definition")]
        public string? Definition { get; set; }

        [JsonPropertyName("example")]
        public string? Example { get; set; }
    }

    public class DailyWordDto
    {
        public int Id { get; set; }
        public int Order { get; set; }
        public string Word { get; set; } = string.Empty;
        public string? PartOfSpeech { get; set; }
        public string Meaning { get; set; } = string.Empty;
        public string? ExampleSentence { get; set; }
        public string? Phonetic { get; set; }
        public string? AudioUrl { get; set; }
        public string Difficulty { get; set; } = "Medium";
        public bool IsLearned { get; set; }
    }

    public class DailyBatchResponseDto
    {
        public DateOnly Date { get; set; }
        public string Timezone { get; set; } = "Asia/Kolkata";
        public List<DailyWordDto> Words { get; set; } = new();
    }
}
