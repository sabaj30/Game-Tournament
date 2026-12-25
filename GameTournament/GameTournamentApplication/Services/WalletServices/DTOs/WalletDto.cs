namespace GameTournamentApplication.Services.WalletServices.DTOs
{
    public record WalletDto
    {
        public int PlayerId { get; init; }
        public string Nickname { get; init; } = string.Empty;
        public long Balance { get; init; }
        public List<CoinTransactionDto> Transactions { get; init; } = [];
    }
}
