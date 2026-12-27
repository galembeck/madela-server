using System.Threading.Channels;
using Api.Options;
using Domain.Services;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Api.Email;

/// <summary>Sends messages in the background, so requests don't wait and don't reveal which accounts exist.</summary>
internal sealed class EmailService(IOptions<EmailOptions> options, ILogger<EmailService> logger)
    : BackgroundService, IEmailService
{
    private readonly Channel<MimeMessage> queue = Channel.CreateBounded<MimeMessage>(100);

    public void SendRecoveryCode(string email, string name, string code, int validMinutes)
    {
        var settings = options.Value;
        if (settings.Host.Length == 0)
        {
            logger.LogWarning("E-mail not sent: configure Email:Host.");
            return;
        }

        var message = new MimeMessage { Subject = "Seu código para criar uma nova senha" };
        message.From.Add(new MailboxAddress(settings.FromName, settings.From));
        message.To.Add(new MailboxAddress(name, email));
        message.Body = new TextPart("plain")
        {
            Text = $"""
                Olá, {name}.

                Use este código para criar uma nova senha no painel da Mádela:

                {code}

                O código vale por {validMinutes} minutos.
                Se você não pediu uma nova senha, ignore este e-mail.
                """
        };
        if (!queue.Writer.TryWrite(message)) logger.LogError("E-mail not sent: the queue is full.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendAsync(message, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // The message holds a recovery code and an address, so log only the error type.
                logger.LogError("E-mail not sent: {Type}", ex.GetType().FullName);
            }
        }
    }

    private async Task SendAsync(MimeMessage message, CancellationToken ct)
    {
        var settings = options.Value;
        using var client = new SmtpClient { Timeout = 15000 };
        var security = !settings.UseTls ? SecureSocketOptions.None
            : settings.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(settings.Host, settings.Port, security, ct);
        if (settings.UserName.Length > 0) await client.AuthenticateAsync(settings.UserName, settings.Password, ct);
        await client.SendAsync(new SmtpSendRequest(message), ct);
        await client.DisconnectAsync(true, ct);
    }
}
