namespace GameTournamentApplication.Services.AuthServices.DTOs
{
    public record RefreshTokenRequest
    {
        public string RefreshToken { get; init; } = string.Empty;
    }
}
