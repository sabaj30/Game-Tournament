namespace GameTournamentApplication.Services.CompetitionServices.DTOs
{
    public record ParticipantDto
    {
        public int PlayerId { get; init; }
        public string Nickname { get; init; } = string.Empty;
    }
}
