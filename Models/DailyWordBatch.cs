namespace LibraryApp.Models
{
    public class DailyWordBatch
    {
        public int Id { get; set; }
        public DateOnly ContentDate { get; set; }
        public string Timezone { get; set; } = "Asia/Kolkata";
        public string Status { get; set; } = "Published"; // "Draft", "Published", "Failed"
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? PublishedAt { get; set; }

        public ICollection<DailyWordBatchItem> Items { get; set; } = new List<DailyWordBatchItem>();
    }
}
