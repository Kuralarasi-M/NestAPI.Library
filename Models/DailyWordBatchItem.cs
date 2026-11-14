namespace LibraryApp.Models
{
    public class DailyWordBatchItem
    {
        public int DailyWordBatchId { get; set; }
        public DailyWordBatch DailyWordBatch { get; set; } = null!;

        public int VocabularyWordId { get; set; }
        public VocabularyWord VocabularyWord { get; set; } = null!;

        public int DisplayOrder { get; set; }
    }
}
