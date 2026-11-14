namespace LibraryApp.Models
{
    public class UserGameAttempt
    {
        public long Id { get; set; }
        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        public string GameType { get; set; } = string.Empty; // "WordScramble", "WordSearch", "WordMatching", "GuessWord", "SentenceBuilder"
        public int Level { get; set; } = 1;
        public int Score { get; set; }
        public int CorrectCount { get; set; }
        public int QuestionCount { get; set; }
        public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
    }
}
