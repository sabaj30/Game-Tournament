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
        public DbSet<Wallet> Wallets => Set<Wallet>();
        public DbSet<CoinTransaction> CoinTransactions => Set<CoinTransaction>();
        public DbSet<Competition> Competitions => Set<Competition>();
        public DbSet<CompetitionParticipant> CompetitionParticipants => Set<CompetitionParticipant>();
        public DbSet<BracketMatch> BracketMatches => Set<BracketMatch>();
        //public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
       // public DbSet<Currency> Currency => Set<Currency>();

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

            modelBuilder.Entity<Wallet>(entity =>
            {
                entity.HasIndex(x => x.PlayerId).IsUnique();

                entity.HasOne(x => x.Player)
                    .WithOne(x => x.Wallet)
                    .HasForeignKey<Wallet>(x => x.PlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<CoinTransaction>(entity =>
            {
                entity.HasIndex(x => x.WalletId);
                entity.HasIndex(x => new { x.WalletId, x.ReferenceKey }).IsUnique();

                entity.HasOne(x => x.Wallet)
                    .WithMany(x => x.Transactions)
                    .HasForeignKey(x => x.WalletId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Competition>(entity =>
            {
                entity.HasIndex(x => x.GameId);

                entity.HasOne(x => x.Game)
                    .WithMany()
                    .HasForeignKey(x => x.GameId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.WinnerPlayer)
                    .WithMany()
                    .HasForeignKey(x => x.WinnerPlayerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CompetitionParticipant>(entity =>
            {
                entity.HasIndex(x => new { x.CompetitionId, x.PlayerId }).IsUnique();

                entity.HasOne(x => x.Competition)
                    .WithMany(x => x.Participants)
                    .HasForeignKey(x => x.CompetitionId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Player)
                    .WithMany(x => x.Competitions)
                    .HasForeignKey(x => x.PlayerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BracketMatch>(entity =>
            {
                entity.HasIndex(x => new { x.CompetitionId, x.Round, x.MatchNumber }).IsUnique();

                entity.HasOne(x => x.Competition)
                    .WithMany(x => x.Matches)
                    .HasForeignKey(x => x.CompetitionId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Player1)
                    .WithMany(x => x.MatchesAsPlayer1)
                    .HasForeignKey(x => x.Player1Id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Player2)
                    .WithMany(x => x.MatchesAsPlayer2)
                    .HasForeignKey(x => x.Player2Id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Winner)
                    .WithMany(x => x.WonMatches)
                    .HasForeignKey(x => x.WinnerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
