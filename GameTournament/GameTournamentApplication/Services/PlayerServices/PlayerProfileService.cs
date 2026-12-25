using GameTournamentDomain.Entities;
using GameTournamentInfrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameTournamentApplication.Services.PlayerServices
{
    public interface IPlayerProfileService
    {
        Task<Player> GetOrCreateAsync(int userId, CancellationToken cancellationToken);
    }

    public class PlayerProfileService : IPlayerProfileService
    {
        private readonly ChampionDbContext _dbContext;

        public PlayerProfileService(ChampionDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // کاربرانی که قبل از این قابلیت ثبتنام کردهاند، اینجا پروفایل و کیف پولشان تکمیل می‌شود
        public async Task<Player> GetOrCreateAsync(int userId, CancellationToken cancellationToken)
        {
            var player = await _dbContext.Players
                .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

            if (player is not null)
            {
                return player;
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);

            if (user is null)
            {
                throw new InvalidOperationException("کاربر یافت نشد");
            }

            var now = DateTime.UtcNow;

            player = new Player
            {
                Nickname = user.UserName,
                UserId = userId,
                TotalScore = 0,
                CreateTime = now,
                UpdateTime = now
            };

            var wallet = new Wallet
            {
                Player = player,
                Balance = 0,
                CreateTime = now,
                UpdateTime = now
            };

            await _dbContext.Players.AddAsync(player, cancellationToken);
            await _dbContext.Wallets.AddAsync(wallet, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return player;
        }
    }
}
