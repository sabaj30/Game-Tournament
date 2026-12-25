using GameTournamentDomain.Common;
using GameTournamentDomain.Enums;

namespace GameTournamentDomain.Entities
{
    public class Competition : BaseEntity<int>
    {
        public string Title { get; set; } = string.Empty;

        public int GameId { get; set; }

        public Game Game { get; set; } = null!;

        public GameMode Mode { get; set; } = GameMode.Solo;

        public CompetitionStatus Status { get; set; } = CompetitionStatus.RegistrationOpen;

        public int PrizeCoins { get; set; } = 1000;

        public int? WinnerPlayerId { get; set; }

        public Player? WinnerPlayer { get; set; }

        public DateTime? StartAt { get; set; }

        public ICollection<CompetitionParticipant> Participants { get; set; } = new List<CompetitionParticipant>();

        public ICollection<BracketMatch> Matches { get; set; } = new List<BracketMatch>();
    }
}
