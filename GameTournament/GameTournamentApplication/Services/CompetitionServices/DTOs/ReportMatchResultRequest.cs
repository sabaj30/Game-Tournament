namespace GameTournamentApplication.Services.CompetitionServices.DTOs
{
    public record ReportMatchResultRequest
    {
        public int WinnerPlayerId { get; init; }
    }
}
