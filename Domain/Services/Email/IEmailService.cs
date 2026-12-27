namespace Domain.Services;

public interface IEmailService
{
    /// <summary>Queues the message and returns at once. Delivery failures are only logged.</summary>
    void SendRecoveryCode(string email, string name, string code, int validMinutes);
}
