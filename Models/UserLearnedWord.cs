namespace LibraryApp.Models
{
    public class UserLearnedWord
    {
        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        public int VocabularyWordId { get; set; }
        public VocabularyWord VocabularyWord { get; set; } = null!;

        public string Status { get; set; } = "Learned"; // "Learning", "Learned"
        public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;
        public DateTime? LearnedAt { get; set; } = DateTime.UtcNow;
    }
}
