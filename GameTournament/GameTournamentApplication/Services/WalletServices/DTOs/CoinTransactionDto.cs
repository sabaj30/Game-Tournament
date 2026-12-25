using GameTournamentDomain.Enums;

namespace GameTournamentApplication.Services.WalletServices.DTOs
{
    public record CoinTransactionDto
    {
        public int Id { get; init; }
        public long Amount { get; init; }
        public long BalanceAfter { get; init; }
        public CoinTransactionType Type { get; init; }
        public string? Description { get; init; }
        public DateTime CreateTime { get; init; }
    }
}
