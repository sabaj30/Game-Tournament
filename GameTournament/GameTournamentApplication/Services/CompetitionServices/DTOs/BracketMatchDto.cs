using GameTournamentDomain.Enums;

namespace GameTournamentApplication.Services.CompetitionServices.DTOs
{
    public record BracketMatchDto
    {
        public int Id { get; init; }
        public int Round { get; init; }
        public int MatchNumber { get; init; }
        public BracketMatchStatus Status { get; init; }
        public int? Player1Id { get; init; }
        public string? Player1Nickname { get; init; }
        public int? Player2Id { get; init; }
        public string? Player2Nickname { get; init; }
        public int? WinnerId { get; init; }
    }
}
