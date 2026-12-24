using GameTournamentApplication.Common.Results;
using GameTournamentApplication.Services.AuthServices.DTOs;

namespace GameTournamentApplication.Services.AuthServices
{
    public interface IAuthService
    {
        Task<Result<TokenResponseDto>> AuthenticateUserAsync(string username, string password, CancellationToken cancellationToken);
        Task<Result<TokenResponseDto>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
        Task<Result> RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
        Task<Result> RegisterUserAsync(RegisterRequest request, CancellationToken cancellationToken);
        Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);
        Task<Result> VerifyResetCodeAsync(VerifyResetCodeRequest request, CancellationToken cancellationToken);
        Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
    }
}
