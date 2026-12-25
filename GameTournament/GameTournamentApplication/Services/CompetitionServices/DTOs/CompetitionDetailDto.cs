namespace GameTournamentApplication.Services.CompetitionServices.DTOs
{
    public record CompetitionDetailDto
    {
        public CompetitionDto Competition { get; init; } = new();
        public List<ParticipantDto> Participants { get; init; } = [];
        public List<BracketMatchDto> Bracket { get; init; } = [];
        public int TotalRounds { get; init; }
    }
}
