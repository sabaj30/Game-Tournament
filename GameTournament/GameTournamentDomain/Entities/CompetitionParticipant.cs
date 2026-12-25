using GameTournamentDomain.Common;

namespace GameTournamentDomain.Entities
{
    public class CompetitionParticipant : BaseEntity<int>
    {
        public int CompetitionId { get; set; }

        public Competition Competition { get; set; } = null!;

        public int PlayerId { get; set; }

        public Player Player { get; set; } = null!;
    }
}
