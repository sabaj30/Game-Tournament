using GameTournamentDomain.Common;

namespace GameTournamentDomain.Entities
{
    public class Wallet : BaseEntity<int>
    {
        public int PlayerId { get; set; }

        public Player Player { get; set; } = null!;

        public long Balance { get; set; }

        public ICollection<CoinTransaction> Transactions { get; set; } = new List<CoinTransaction>();
    }
}
