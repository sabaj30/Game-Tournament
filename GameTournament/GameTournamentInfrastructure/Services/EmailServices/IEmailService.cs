namespace GameTournamentInfrastructure.Services.EmailServices
{
    public interface IEmailService
    {
        Task SendPasswordResetCodeAsync(string toEmail, string code, CancellationToken cancellationToken);
    }
}
