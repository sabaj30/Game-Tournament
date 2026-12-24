namespace GameTournamentApplication.Services.AuthServices.DTOs
{
    public record VerifyResetCodeRequest
    {
        public string Email { get; init; } = string.Empty;
        public string Code { get; init; } = string.Empty;
    }
}
