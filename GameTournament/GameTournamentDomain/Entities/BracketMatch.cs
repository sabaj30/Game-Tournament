using GameTournamentDomain.Common;
using GameTournamentDomain.Enums;

namespace GameTournamentDomain.Entities
{
    public class BracketMatch : BaseEntity<int>
    {
        public int CompetitionId { get; set; }

        public Competition Competition { get; set; } = null!;

        public int Round { get; set; }

        public int MatchNumber { get; set; }

        public int? Player1Id { get; set; }

        public Player? Player1 { get; set; }

        public int? Player2Id { get; set; }

        public Player? Player2 { get; set; }

        public int? WinnerId { get; set; }

        public Player? Winner { get; set; }

        public BracketMatchStatus Status { get; set; } = BracketMatchStatus.Pending;
    }
}
