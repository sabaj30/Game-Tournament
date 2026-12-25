using GameTournamentApplication.Common.Errors;
using GameTournamentApplication.Common.Results;
using GameTournamentApplication.Services.CompetitionServices.DTOs;
using GameTournamentApplication.Services.PlayerServices;
using GameTournamentDomain.Entities;
using GameTournamentDomain.Enums;
using GameTournamentInfrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace GameTournamentApplication.Services.CompetitionServices
{
    public class CompetitionService : ICompetitionService
    {
        private readonly ChampionDbContext _dbContext;
        private readonly IPlayerProfileService _playerProfileService;

        public CompetitionService(ChampionDbContext dbContext, IPlayerProfileService playerProfileService)
        {
            _dbContext = dbContext;
            _playerProfileService = playerProfileService;
        }

        public async Task<Result<int>> CreateAsync(CreateCompetitionRequest request, CancellationToken cancellationToken)
        {
            var title = (request.Title ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                return Result<int>.Failure(Error.Validation("عنوان مسابقه نمی‌تواند خالی باشد"));
            }

            if (request.PrizeCoins <= 0)
            {
                return Result<int>.Failure(Error.Validation("جایزه باید بزرگتر از صفر باشد"));
            }

            var game = await _dbContext.Games
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.GameId && x.IsActive, cancellationToken);

            if (game is null)
            {
                return Result<int>.Failure(Error.NotFound("بازی موردنظر پیدا نشد یا غیرفعال است"));
            }

            var competition = new Competition
            {
                Title = title,
                GameId = request.GameId,
                Mode = GameMode.Solo,
                Status = CompetitionStatus.RegistrationOpen,
                PrizeCoins = request.PrizeCoins,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            };

            await _dbContext.Competitions.AddAsync(competition, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result<int>.Success(competition.Id);
        }

        public async Task<Result<List<CompetitionDto>>> GetAllAsync(CancellationToken cancellationToken)
        {
            var competitions = await _dbContext.Competitions
                .AsNoTracking()
                .Select(x => new CompetitionDto
                {
                    Id = x.Id,
                    Title = x.Title,
                    GameId = x.GameId,
                    GameName = x.Game.Name,
                    Mode = x.Mode,
                    Status = x.Status,
                    PrizeCoins = x.PrizeCoins,
                    WinnerPlayerId = x.WinnerPlayerId,
                    WinnerNickname = x.WinnerPlayer != null ? x.WinnerPlayer.Nickname : null,
                    ParticipantCount = x.Participants.Count,
                    StartAt = x.StartAt
                })
                .OrderByDescending(x => x.Id)
                .ToListAsync(cancellationToken);

            return Result<List<CompetitionDto>>.Success(competitions);
        }

        public async Task<Result<CompetitionDetailDto>> GetByIdAsync(int competitionId, CancellationToken cancellationToken)
        {
            var competition = await _dbContext.Competitions
                .AsNoTracking()
                .Where(x => x.Id == competitionId)
                .Select(x => new CompetitionDto
                {
                    Id = x.Id,
                    Title = x.Title,
                    GameId = x.GameId,
                    GameName = x.Game.Name,
                    Mode = x.Mode,
                    Status = x.Status,
                    PrizeCoins = x.PrizeCoins,
                    WinnerPlayerId = x.WinnerPlayerId,
                    WinnerNickname = x.WinnerPlayer != null ? x.WinnerPlayer.Nickname : null,
                    ParticipantCount = x.Participants.Count,
                    StartAt = x.StartAt
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (competition is null)
            {
                return Result<CompetitionDetailDto>.Failure(Error.NotFound("مسابقه موردنظر پیدا نشد"));
            }

            var participants = await _dbContext.CompetitionParticipants
                .AsNoTracking()
                .Where(x => x.CompetitionId == competitionId)
                .Select(x => new ParticipantDto
                {
                    PlayerId = x.PlayerId,
                    Nickname = x.Player.Nickname
                })
                .ToListAsync(cancellationToken);

            var matches = await _dbContext.BracketMatches
                .AsNoTracking()
                .Where(x => x.CompetitionId == competitionId)
                .OrderBy(x => x.Round)
                .ThenBy(x => x.MatchNumber)
                .ToListAsync(cancellationToken);

            var playerIds = matches
                .SelectMany(x => new[] { x.Player1Id, x.Player2Id, x.WinnerId })
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .Distinct()
                .ToList();

            var nicknames = await _dbContext.Players
                .AsNoTracking()
                .Where(x => playerIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Nickname, cancellationToken);

            var bracket = matches.Select(x => new BracketMatchDto
            {
                Id = x.Id,
                Round = x.Round,
                MatchNumber = x.MatchNumber,
                Status = x.Status,
                Player1Id = x.Player1Id,
                Player1Nickname = x.Player1Id.HasValue ? nicknames.GetValueOrDefault(x.Player1Id.Value) : null,
                Player2Id = x.Player2Id,
                Player2Nickname = x.Player2Id.HasValue ? nicknames.GetValueOrDefault(x.Player2Id.Value) : null,
                WinnerId = x.WinnerId
            }).ToList();

            return Result<CompetitionDetailDto>.Success(new CompetitionDetailDto
            {
                Competition = competition,
                Participants = participants,
                Bracket = bracket,
                TotalRounds = matches.Count == 0 ? 0 : matches.Max(x => x.Round)
            });
        }

        public async Task<Result> JoinAsync(int competitionId, int userId, CancellationToken cancellationToken)
        {
            var status = await _dbContext.Competitions
                .AsNoTracking()
                .Where(x => x.Id == competitionId)
                .Select(x => (CompetitionStatus?)x.Status)
                .FirstOrDefaultAsync(cancellationToken);

            if (status is null)
            {
                return Result.Failure(Error.NotFound("مسابقه موردنظر پیدا نشد"));
            }

            if (status != CompetitionStatus.RegistrationOpen)
            {
                return Result.Failure(Error.Validation("ثبتنام در این مسابقه بسته شده است"));
            }

            var player = await _playerProfileService.GetOrCreateAsync(userId, cancellationToken);

            var alreadyJoined = await _dbContext.CompetitionParticipants
                .AnyAsync(x => x.CompetitionId == competitionId && x.PlayerId == player.Id, cancellationToken);

            if (alreadyJoined)
            {
                return Result.Failure(Error.Conflict("شما قبلاً در این مسابقه ثبتنام کردهاید"));
            }

            await _dbContext.CompetitionParticipants.AddAsync(new CompetitionParticipant
            {
                CompetitionId = competitionId,
                PlayerId = player.Id,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }

        public async Task<Result> StartAsync(int competitionId, CancellationToken cancellationToken)
        {
            var competition = await _dbContext.Competitions
                .FirstOrDefaultAsync(x => x.Id == competitionId, cancellationToken);

            if (competition is null)
            {
                return Result.Failure(Error.NotFound("مسابقه موردنظر پیدا نشد"));
            }

            if (competition.Status != CompetitionStatus.RegistrationOpen)
            {
                return Result.Failure(Error.Validation("مسابقه در مرحله ثبتنام نیست"));
            }

            var playerIds = await _dbContext.CompetitionParticipants
                .AsNoTracking()
                .Where(x => x.CompetitionId == competitionId)
                .Select(x => x.PlayerId)
                .ToListAsync(cancellationToken);

            if (playerIds.Count < 2)
            {
                return Result.Failure(Error.Validation("برای شروع مسابقه حداقل ۲ شرکتکننده لازم است"));
            }

            var bracketSize = NextPowerOfTwo(playerIds.Count);
            var rounds = (int)Math.Log2(bracketSize);

            // قرعهکشی تصادفی جایگاهها
            var shuffled = playerIds
                .OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue))
                .ToList();

            var slots = new int?[bracketSize];
            for (var i = 0; i < shuffled.Count; i++)
            {
                slots[i] = shuffled[i];
            }

            var now = DateTime.UtcNow;
            var matches = new List<BracketMatch>();

            for (var round = 1; round <= rounds; round++)
            {
                var matchCount = bracketSize / (1 << round);

                for (var number = 1; number <= matchCount; number++)
                {
                    var match = new BracketMatch
                    {
                        CompetitionId = competitionId,
                        Round = round,
                        MatchNumber = number,
                        Status = BracketMatchStatus.Pending,
                        CreateTime = now,
                        UpdateTime = now
                    };

                    if (round == 1)
                    {
                        match.Player1Id = slots[(number - 1) * 2];
                        match.Player2Id = slots[(number - 1) * 2 + 1];
                    }

                    matches.Add(match);
                }
            }

            // وضعیت اولیه دور اول: بازیهای دارای Bye خودکار برنده دارند
            foreach (var match in matches.Where(x => x.Round == 1))
            {
                if (match.Player1Id.HasValue && match.Player2Id.HasValue)
                {
                    match.Status = BracketMatchStatus.Ready;
                }
                else
                {
                    match.Status = BracketMatchStatus.Bye;
                    match.WinnerId = match.Player1Id ?? match.Player2Id;
                }
            }

            for (var round = 1; round < rounds; round++)
            {
                foreach (var match in matches.Where(x => x.Round == round && x.Status == BracketMatchStatus.Bye).ToList())
                {
                    AdvanceWinner(matches, match, match.WinnerId, rounds);
                }

                foreach (var target in matches.Where(x => x.Round == round + 1))
                {
                    var feeders = matches.Where(x =>
                        x.Round == round &&
                        (x.MatchNumber == 2 * target.MatchNumber - 1 || x.MatchNumber == 2 * target.MatchNumber)).ToList();

                    if (target.Player1Id.HasValue && target.Player2Id.HasValue)
                    {
                        target.Status = BracketMatchStatus.Ready;
                    }
                    else if (feeders.All(x => x.Status is BracketMatchStatus.Bye or BracketMatchStatus.Completed))
                    {
                        target.Status = BracketMatchStatus.Bye;
                        target.WinnerId = target.Player1Id ?? target.Player2Id;
                    }
                    else
                    {
                        target.Status = BracketMatchStatus.Pending;
                    }
                }
            }

            await _dbContext.BracketMatches.AddRangeAsync(matches, cancellationToken);

            competition.Status = CompetitionStatus.InProgress;
            competition.StartAt = now;
            competition.UpdateTime = now;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }

        public async Task<Result> ReportMatchResultAsync(int competitionId, int matchId, int winnerPlayerId, CancellationToken cancellationToken)
        {
            var competition = await _dbContext.Competitions
                .FirstOrDefaultAsync(x => x.Id == competitionId, cancellationToken);

            if (competition is null)
            {
                return Result.Failure(Error.NotFound("مسابقه موردنظر پیدا نشد"));
            }

            if (competition.Status != CompetitionStatus.InProgress)
            {
                return Result.Failure(Error.Validation("مسابقه در حال برگزاری نیست"));
            }

            var matches = await _dbContext.BracketMatches
                .Where(x => x.CompetitionId == competitionId)
                .ToListAsync(cancellationToken);

            var match = matches.FirstOrDefault(x => x.Id == matchId);

            if (match is null)
            {
                return Result.Failure(Error.NotFound("بازی موردنظر در براکت پیدا نشد"));
            }

            if (match.Status != BracketMatchStatus.Ready)
            {
                return Result.Failure(Error.Validation("این بازی هنوز آماده گزارش نتیجه نیست"));
            }

            if (winnerPlayerId != match.Player1Id && winnerPlayerId != match.Player2Id)
            {
                return Result.Failure(Error.Validation("برنده باید یکی از شرکتکنندگان همین بازی باشد"));
            }

            var rounds = matches.Max(x => x.Round);
            var now = DateTime.UtcNow;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                match.WinnerId = winnerPlayerId;
                match.Status = BracketMatchStatus.Completed;
                match.UpdateTime = now;

                AdvanceWinner(matches, match, winnerPlayerId, rounds);

                if (match.Round == rounds)
                {
                    competition.Status = CompetitionStatus.Finished;
                    competition.WinnerPlayerId = winnerPlayerId;
                    competition.UpdateTime = now;

                    await CreditPrizeAsync(competition, winnerPlayerId, cancellationToken);
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }

            return Result.Success();
        }

        // برنده را به خانه متناظر در دور بعد میبرد و Byeهای بعدی را هم حل میکند
        private static void AdvanceWinner(List<BracketMatch> matches, BracketMatch source, int? winnerId, int rounds)
        {
            if (source.Round >= rounds)
            {
                return;
            }

            var nextNumber = (source.MatchNumber + 1) / 2;
            var next = matches.Single(x => x.Round == source.Round + 1 && x.MatchNumber == nextNumber);

            if (source.MatchNumber % 2 == 1)
            {
                next.Player1Id = winnerId;
            }
            else
            {
                next.Player2Id = winnerId;
            }

            if (winnerId is null)
            {
                return;
            }

            var feeders = matches.Where(x =>
                x.Round == source.Round &&
                (x.MatchNumber == 2 * nextNumber - 1 || x.MatchNumber == 2 * nextNumber)).ToList();

            var allFeedersDecided = feeders.All(x =>
                x.Status is BracketMatchStatus.Bye or BracketMatchStatus.Completed);

            if (next.Player1Id.HasValue && next.Player2Id.HasValue)
            {
                next.Status = BracketMatchStatus.Ready;
            }
            else if (allFeedersDecided && (next.Player1Id.HasValue ^ next.Player2Id.HasValue))
            {
                next.Status = BracketMatchStatus.Bye;
                next.WinnerId = next.Player1Id ?? next.Player2Id;
                AdvanceWinner(matches, next, next.WinnerId, rounds);
            }
            else
            {
                next.Status = BracketMatchStatus.Pending;
            }
        }

        private async Task CreditPrizeAsync(Competition competition, int winnerPlayerId, CancellationToken cancellationToken)
        {
            var referenceKey = $"PRIZE:{competition.Id}:{winnerPlayerId}";
            var now = DateTime.UtcNow;

            var wallet = await _dbContext.Wallets
                .FirstOrDefaultAsync(x => x.PlayerId == winnerPlayerId, cancellationToken);

            if (wallet is null)
            {
                wallet = new Wallet
                {
                    PlayerId = winnerPlayerId,
                    Balance = 0,
                    CreateTime = now,
                    UpdateTime = now
                };
                await _dbContext.Wallets.AddAsync(wallet, cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            var alreadyPaid = await _dbContext.CoinTransactions
                .AnyAsync(x => x.WalletId == wallet.Id && x.ReferenceKey == referenceKey, cancellationToken);

            if (alreadyPaid)
            {
                return;
            }

            wallet.Balance += competition.PrizeCoins;
            wallet.UpdateTime = now;

            await _dbContext.CoinTransactions.AddAsync(new CoinTransaction
            {
                WalletId = wallet.Id,
                Amount = competition.PrizeCoins,
                BalanceAfter = wallet.Balance,
                Type = CoinTransactionType.Prize,
                ReferenceKey = referenceKey,
                Description = $"جایزه قهرمانی مسابقه «{competition.Title}»",
                CreateTime = now,
                UpdateTime = now
            }, cancellationToken);
        }

        private static int NextPowerOfTwo(int value)
        {
            var result = 2;
            while (result < value)
            {
                result *= 2;
            }
            return result;
        }
    }
}
