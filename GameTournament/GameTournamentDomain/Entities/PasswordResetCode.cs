using GameTournamentDomain.Common;

namespace GameTournamentDomain.Entities
{
    public class PasswordResetCode : BaseEntity<int>
    {
        public string CodeHash { get; set; } = string.Empty;

        public int UserId { get; set; }

        public User User { get; set; } = null!;

        public DateTime ExpiresAt { get; set; }

        public DateTime? UsedAt { get; set; }

        public int FailedAttempts { get; set; }
    }
}
