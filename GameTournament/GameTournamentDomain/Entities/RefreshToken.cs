using GameTournamentDomain.Common;

namespace GameTournamentDomain.Entities
{
    public class RefreshToken : BaseEntity<int>
    {
        public string TokenHash { get; set; } = string.Empty;

        public int UserId { get; set; }

        public User User { get; set; } = null!;

        public DateTime ExpiresAt { get; set; }

        public DateTime? RevokedAt { get; set; }
    }
}
