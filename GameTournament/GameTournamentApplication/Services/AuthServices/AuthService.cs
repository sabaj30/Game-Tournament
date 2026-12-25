using GameTournamentApplication.Common.Errors;
using GameTournamentApplication.Common.Results;
using GameTournamentApplication.Services.AuthServices.DTOs;
using GameTournamentApplication.Services.JwtServices;
using GameTournamentDomain.Entities;
using GameTournamentInfrastructure.Persistence;
using GameTournamentInfrastructure.Services.EmailServices;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GameTournamentApplication.Services.AuthServices
{
    public class AuthService : IAuthService
    {
        private readonly ChampionDbContext _championDbContext;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IJwtService _jwtService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            ChampionDbContext championDbContext,
            IPasswordHasher<User> passwordHasher,
            IJwtService jwtService,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<AuthService> logger)
        {
            _championDbContext = championDbContext;
            _passwordHasher = passwordHasher;
            _jwtService = jwtService;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<Result<TokenResponseDto>> AuthenticateUserAsync(string username, string password, CancellationToken cancellationToken)
        {
            var user = await _championDbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(n => n.UserName == username, cancellationToken);

            if (user == null)
            {
                return Result<TokenResponseDto>.Failure(Error.Validation("نام کاربری یا رمز عبور اشتباه است"));
            }

            var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

            if (verifyResult == PasswordVerificationResult.Failed)
            {
                return Result<TokenResponseDto>.Failure(Error.Validation("نام کاربری یا رمز عبور اشتباه است"));
            }

            return await IssueTokenPairAsync(user, cancellationToken);
        }

        public async Task<Result<TokenResponseDto>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return Result<TokenResponseDto>.Failure(Error.Validation("توکن رفرش ارسال نشده است"));
            }

            var tokenHash = SecurityTokens.Hash(request.RefreshToken);

            var storedToken = await _championDbContext.RefreshTokens
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

            if (storedToken is null)
            {
                return Result<TokenResponseDto>.Failure(Error.Validation("توکن رفرش معتبر نیست"));
            }

            var now = DateTime.UtcNow;

            if (storedToken.RevokedAt is not null)
            {
                // احتمال سرقت توکن: باطل کردن همه توکن‌های فعال کاربر
                var activeTokens = await _championDbContext.RefreshTokens
                    .Where(x => x.UserId == storedToken.UserId && x.RevokedAt == null)
                    .ToListAsync(cancellationToken);

                foreach (var token in activeTokens)
                {
                    token.RevokedAt = now;
                    token.UpdateTime = now;
                }

                await _championDbContext.SaveChangesAsync(cancellationToken);

                return Result<TokenResponseDto>.Failure(Error.Validation("توکن رفرش قبلاً استفاده یا باطل شده است"));
            }

            if (storedToken.ExpiresAt <= now)
            {
                return Result<TokenResponseDto>.Failure(Error.Validation("توکن رفرش منقضی شده است"));
            }

            storedToken.RevokedAt = now;
            storedToken.UpdateTime = now;
            await _championDbContext.SaveChangesAsync(cancellationToken);

            return await IssueTokenPairAsync(storedToken.User, cancellationToken);
        }

        public async Task<Result> RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return Result.Failure(Error.Validation("توکن رفرش ارسال نشده است"));
            }

            var tokenHash = SecurityTokens.Hash(refreshToken);
            var storedToken = await _championDbContext.RefreshTokens
                .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

            if (storedToken is null)
            {
                return Result.Success();
            }

            if (storedToken.RevokedAt is null)
            {
                storedToken.RevokedAt = DateTime.UtcNow;
                storedToken.UpdateTime = DateTime.UtcNow;
                await _championDbContext.SaveChangesAsync(cancellationToken);
            }

            return Result.Success();
        }

        public async Task<Result> RegisterUserAsync(RegisterRequest request, CancellationToken cancellationToken)
        {
            var userExists = await _championDbContext.Users
                .AnyAsync(x => x.UserName == request.UserName, cancellationToken);

            if (userExists)
            {
                return Result.Failure(Error.Conflict("این نام کاربری قبلاً استفاده شده است"));
            }

            var emailExists = await _championDbContext.Users
                .AnyAsync(x => x.Email == request.Email, cancellationToken);

            if (emailExists)
            {
                return Result.Failure(Error.Conflict("این ایمیل قبلاً استفاده شده است"));
            }

            var newUser = new User
            {
                Email = request.Email,
                UserName = request.UserName
            };

            var passwordHash = _passwordHasher.HashPassword(newUser, request.Password);

            newUser.PasswordHash = passwordHash;

            // همزمان با ثبتنام، پروفایل پلیر و کیف پولش هم ساخته می‌شود (یک تراکنش)
            var player = new Player
            {
                Nickname = request.UserName,
                User = newUser,
                TotalScore = 0,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            };

            var wallet = new Wallet
            {
                Player = player,
                Balance = 0,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            };

            await _championDbContext.Users.AddAsync(newUser, cancellationToken);
            await _championDbContext.Players.AddAsync(player, cancellationToken);
            await _championDbContext.Wallets.AddAsync(wallet, cancellationToken);
            await _championDbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }

        public async Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
        {
            var normalizedEmail = (request.Email ?? string.Empty).Trim().ToLowerInvariant();

            var user = await _championDbContext.Users
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken);

            // برای جلوگیری از شناسایی ایمیل‌های ثبت‌شده، پاسخ یکسان است
            if (user is null)
            {
                _logger.LogInformation("درخواست بازیابی رمز عبور برای ایمیل ثبت‌نشده: {Email}", normalizedEmail);
                return Result.Success();
            }

            var now = DateTime.UtcNow;

            var previousCodes = await _championDbContext.PasswordResetCodes
                .Where(x => x.UserId == user.Id && x.UsedAt == null)
                .ToListAsync(cancellationToken);

            _championDbContext.PasswordResetCodes.RemoveRange(previousCodes);

            var code = SecurityTokens.GenerateSixDigitCode();

            var resetCode = new PasswordResetCode
            {
                CodeHash = SecurityTokens.Hash(code),
                UserId = user.Id,
                ExpiresAt = now.AddMinutes(GetResetCodeExpireMinutes()),
                FailedAttempts = 0,
                CreateTime = now,
                UpdateTime = now
            };

            await _championDbContext.PasswordResetCodes.AddAsync(resetCode, cancellationToken);
            await _championDbContext.SaveChangesAsync(cancellationToken);

            try
            {
                await _emailService.SendPasswordResetCodeAsync(user.Email, code, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "ارسال کد بازیابی رمز عبور به {Email} شکست خورد", user.Email);
                _championDbContext.PasswordResetCodes.Remove(resetCode);
                await _championDbContext.SaveChangesAsync(cancellationToken);
                return Result.Failure(Error.ServerError("ارسال ایمیل با شکست مواجه شد. لطفاً بعداً تلاش کنید"));
            }

            return Result.Success();
        }

        public async Task<Result> VerifyResetCodeAsync(VerifyResetCodeRequest request, CancellationToken cancellationToken)
        {
            var (_, _, error) = await FindValidResetCodeAsync(request.Email, request.Code, true, cancellationToken);

            return error is null ? Result.Success() : Result.Failure(error);
        }

        public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
        {
            var (user, resetCode, error) = await FindValidResetCodeAsync(request.Email, request.Code, true, cancellationToken);

            if (error is not null)
            {
                return Result.Failure(error);
            }

            var now = DateTime.UtcNow;

            user!.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
            user.UpdateTime = now;
            resetCode!.UsedAt = now;
            resetCode.UpdateTime = now;

            // پس از تغییر رمز، تمام توکن‌های رفرش قبلی باطل می‌شوند
            var activeTokens = await _championDbContext.RefreshTokens
                .Where(x => x.UserId == user.Id && x.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
                token.UpdateTime = now;
            }

            await _championDbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }

        private async Task<Result<TokenResponseDto>> IssueTokenPairAsync(User user, CancellationToken cancellationToken)
        {
            var accessTokenExpiresAt = _jwtService.GetAccessTokenExpiration();
            var accessToken = _jwtService.GenerateToken(user, cancellationToken, accessTokenExpiresAt);

            var refreshToken = _jwtService.GenerateRefreshToken();
            var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(GetRefreshTokenExpireDays());

            var refreshTokenEntity = new RefreshToken
            {
                TokenHash = SecurityTokens.Hash(refreshToken),
                UserId = user.Id,
                ExpiresAt = refreshTokenExpiresAt,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            };

            await _championDbContext.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
            await _championDbContext.SaveChangesAsync(cancellationToken);

            return Result<TokenResponseDto>.Success(new TokenResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                AccessTokenExpiresAt = accessTokenExpiresAt,
                RefreshTokenExpiresAt = refreshTokenExpiresAt
            });
        }

        private async Task<(User? User, PasswordResetCode? ResetCode, Error? Error)> FindValidResetCodeAsync(
            string email,
            string code,
            bool countFailedAttempt,
            CancellationToken cancellationToken)
        {
            var normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();

            var user = await _championDbContext.Users
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken);

            if (user is null)
            {
                return (null, null, Error.Validation("کد تایید معتبر نیست"));
            }

            var codeHash = SecurityTokens.Hash((code ?? string.Empty).Trim());

            var resetCode = await _championDbContext.PasswordResetCodes
                .FirstOrDefaultAsync(
                    x => x.UserId == user.Id && x.CodeHash == codeHash && x.UsedAt == null,
                    cancellationToken);

            var now = DateTime.UtcNow;
            Error? error = null;

            if (resetCode is null)
            {
                error = Error.Validation("کد تایید معتبر نیست");
            }
            else if (resetCode.ExpiresAt <= now)
            {
                error = Error.Validation("کد تایید منقضی شده است. کد جدید درخواست کنید");
            }
            else if (resetCode.FailedAttempts >= GetMaxResetCodeAttempts())
            {
                error = Error.Validation("تعداد تلاش‌های نادرست بیش از حد مجاز است. کد جدید درخواست کنید");
            }

            if (error is not null)
            {
                if (countFailedAttempt && resetCode is not null)
                {
                    resetCode.FailedAttempts++;
                    resetCode.UpdateTime = now;
                    await _championDbContext.SaveChangesAsync(cancellationToken);
                }

                return (null, null, error);
            }

            return (user, resetCode, null);
        }

        private int GetRefreshTokenExpireDays()
            => int.TryParse(_configuration["Jwt:RefreshTokenExpireDays"], out var days) ? days : 7;

        private int GetResetCodeExpireMinutes()
            => int.TryParse(_configuration["Email:ResetCodeExpireMinutes"], out var minutes) ? minutes : 10;

        private int GetMaxResetCodeAttempts()
            => int.TryParse(_configuration["Email:MaxResetCodeAttempts"], out var attempts) ? attempts : 5;
    }
}
