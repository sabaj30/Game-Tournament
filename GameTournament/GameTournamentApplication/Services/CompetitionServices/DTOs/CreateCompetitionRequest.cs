namespace GameTournamentApplication.Services.CompetitionServices.DTOs
{
    public record CreateCompetitionRequest
    {
        public string Title { get; init; } = string.Empty;
        public int GameId { get; init; }
        public int PrizeCoins { get; init; } = 1000;
    }
}
