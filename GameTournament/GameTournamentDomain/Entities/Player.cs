using GameTournamentDomain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GameTournamentDomain.Entities
{
    public class Player : BaseEntity<int>
    {

        public string Nickname { get; set; }
        public int TotalScore { get; set; }
        public int UserId { get; set; }


        public User User { get; set; }

        public Wallet? Wallet { get; set; }

        public ICollection<Team> Teams { get; set; } = [];

        public ICollection<CompetitionParticipant> Competitions { get; set; } = [];

        public ICollection<BracketMatch> MatchesAsPlayer1 { get; set; } = [];

        public ICollection<BracketMatch> MatchesAsPlayer2 { get; set; } = [];

        public ICollection<BracketMatch> WonMatches { get; set; } = [];
    }
}
