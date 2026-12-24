using GameTournamentDomain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameTournamentInfrastructure.Persistence
{
    public class ChampionDbContext : DbContext
    {
        public ChampionDbContext(DbContextOptions<ChampionDbContext> options)
            : base(options)
        {

        }

        public DbSet<Player> Players => Set<Player>();
        public DbSet<Team> Teams => Set<Team>();
        public DbSet<Game> Games => Set<Game>();
        public DbSet<Tournament> Tournaments => Set<Tournament>();
        public DbSet<User> Users => Set<User>();
        public DbSet<TournamentGame> TournamentGames => Set<TournamentGame>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();
        //public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
       // public DbSet<Currency> Currency => Set<Currency>();
        //public DbSet<Wallet> Wallets => Set<Wallet>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasIndex(x => x.TokenHash).IsUnique();
                entity.HasIndex(x => x.UserId);

                entity.HasOne(x => x.User)
                    .WithMany(x => x.RefreshTokens)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PasswordResetCode>(entity =>
            {
                entity.HasIndex(x => x.UserId);

                entity.HasOne(x => x.User)
                    .WithMany(x => x.PasswordResetCodes)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
