namespace GameTournamentApplication.Services.WalletServices.DTOs
{
    public record LeaderboardEntryDto
    {
        public int PlayerId { get; init; }
        public string Nickname { get; init; } = string.Empty;
        public long Coins { get; init; }
        public int Wins { get; init; }
    }
}
