namespace GameTournamentApplication.Services.AuthServices.DTOs
{
    public record ForgotPasswordRequest
    {
        public string Email { get; init; } = string.Empty;
    }
}
