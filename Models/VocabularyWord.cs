namespace LibraryApp.Models
{
    public class VocabularyWord
    {
        public int Id { get; set; }
        public string Word { get; set; } = string.Empty;
        public string? PartOfSpeech { get; set; }
        public string Meaning { get; set; } = string.Empty;
        public string? ExampleSentence { get; set; }
        public string? Phonetic { get; set; }
        public string? AudioUrl { get; set; }
        public string Difficulty { get; set; } = "Medium";
        public string Source { get; set; } = "Curated";
        public DateTime FetchedAt { get; set; } = DateTime.UtcNow;

        public ICollection<DailyWordBatchItem> BatchItems { get; set; } = new List<DailyWordBatchItem>();
        public ICollection<UserLearnedWord> UserLearnedWords { get; set; } = new List<UserLearnedWord>();
    }
}
