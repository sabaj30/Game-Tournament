using GameTournamentDomain.Common;
using GameTournamentDomain.Enums;

namespace GameTournamentDomain.Entities
{
    public class CoinTransaction : BaseEntity<int>
    {
        public int WalletId { get; set; }

        public Wallet Wallet { get; set; } = null!;

        public long Amount { get; set; }

        public long BalanceAfter { get; set; }

        public CoinTransactionType Type { get; set; }

        // کلید یکتا برای جلوگیری از واریز تکراری (مثلاً PRIZE:12:7)
        public string ReferenceKey { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
