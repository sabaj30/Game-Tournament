using GameTournamentApplication.Common.Results;
using GameTournamentApplication.Services.CompetitionServices.DTOs;

namespace GameTournamentApplication.Services.CompetitionServices
{
    public interface ICompetitionService
    {
        Task<Result<int>> CreateAsync(CreateCompetitionRequest request, CancellationToken cancellationToken);
        Task<Result<List<CompetitionDto>>> GetAllAsync(CancellationToken cancellationToken);
        Task<Result<CompetitionDetailDto>> GetByIdAsync(int competitionId, CancellationToken cancellationToken);
        Task<Result> JoinAsync(int competitionId, int userId, CancellationToken cancellationToken);
        Task<Result> StartAsync(int competitionId, CancellationToken cancellationToken);
        Task<Result> ReportMatchResultAsync(int competitionId, int matchId, int winnerPlayerId, CancellationToken cancellationToken);
    }
}
