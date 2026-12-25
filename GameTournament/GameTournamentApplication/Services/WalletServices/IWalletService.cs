using GameTournamentApplication.Common.Results;
using GameTournamentApplication.Services.WalletServices.DTOs;

namespace GameTournamentApplication.Services.WalletServices
{
    public interface IWalletService
    {
        Task<Result<WalletDto>> GetMyWalletAsync(int userId, CancellationToken cancellationToken);
        Task<Result<List<LeaderboardEntryDto>>> GetLeaderboardAsync(int top, CancellationToken cancellationToken);
    }
}
