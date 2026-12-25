using GameTournamentDomain.Enums;

namespace GameTournamentApplication.Services.CompetitionServices.DTOs
{
    public record CompetitionDto
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public int GameId { get; init; }
        public string GameName { get; init; } = string.Empty;
        public GameMode Mode { get; init; }
        public CompetitionStatus Status { get; init; }
        public int PrizeCoins { get; init; }
        public int? WinnerPlayerId { get; init; }
        public string? WinnerNickname { get; init; }
        public int ParticipantCount { get; init; }
        public DateTime? StartAt { get; init; }
    }
}
