using GameTournamentApplication.Common.Results;
using GameTournamentApplication.Services.PlayerServices;
using GameTournamentApplication.Services.WalletServices.DTOs;
using GameTournamentInfrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameTournamentApplication.Services.WalletServices
{
    public class WalletService : IWalletService
    {
        private readonly ChampionDbContext _dbContext;
        private readonly IPlayerProfileService _playerProfileService;

        public WalletService(ChampionDbContext dbContext, IPlayerProfileService playerProfileService)
        {
            _dbContext = dbContext;
            _playerProfileService = playerProfileService;
        }

        public async Task<Result<WalletDto>> GetMyWalletAsync(int userId, CancellationToken cancellationToken)
        {
            var player = await _playerProfileService.GetOrCreateAsync(userId, cancellationToken);

            var wallet = await _dbContext.Wallets
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.PlayerId == player.Id, cancellationToken);

            if (wallet is null)
            {
                return Result<WalletDto>.Success(new WalletDto
                {
                    PlayerId = player.Id,
                    Nickname = player.Nickname
                });
            }

            var transactions = await _dbContext.CoinTransactions
                .AsNoTracking()
                .Where(x => x.WalletId == wallet.Id)
                .OrderByDescending(x => x.Id)
                .Select(x => new CoinTransactionDto
                {
                    Id = x.Id,
                    Amount = x.Amount,
                    BalanceAfter = x.BalanceAfter,
                    Type = x.Type,
                    Description = x.Description,
                    CreateTime = x.CreateTime
                })
                .ToListAsync(cancellationToken);

            return Result<WalletDto>.Success(new WalletDto
            {
                PlayerId = player.Id,
                Nickname = player.Nickname,
                Balance = wallet.Balance,
                Transactions = transactions
            });
        }

        public async Task<Result<List<LeaderboardEntryDto>>> GetLeaderboardAsync(int top, CancellationToken cancellationToken)
        {
            var take = Math.Clamp(top, 1, 100);

            var entries = await _dbContext.Wallets
                .AsNoTracking()
                .Select(x => new LeaderboardEntryDto
                {
                    PlayerId = x.PlayerId,
                    Nickname = x.Player.Nickname,
                    Coins = x.Balance,
                    Wins = _dbContext.BracketMatches.Count(m => m.WinnerId == x.PlayerId &&
                        m.Status == GameTournamentDomain.Enums.BracketMatchStatus.Completed)
                })
                .OrderByDescending(x => x.Coins)
                .ThenByDescending(x => x.Wins)
                .Take(take)
                .ToListAsync(cancellationToken);

            return Result<List<LeaderboardEntryDto>>.Success(entries);
        }
    }
}
