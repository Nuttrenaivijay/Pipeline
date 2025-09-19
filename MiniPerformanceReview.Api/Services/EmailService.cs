using MailKit.Net.Smtp;
using MimeKit;
using MiniPerformanceReview.Api.Configuration;

namespace MiniPerformanceReview.Api.Services;

public interface IEmailService
{
    Task SendAsync(string toEmail, string subject, string htmlBody);
}

public class EmailService : IEmailService
{
    private readonly SmtpOptions _options;
    public EmailService(Microsoft.Extensions.Options.IOptions<SmtpOptions> options) => _options = options.Value;

    public async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_options.Host, _options.Port, MailKit.Security.SecureSocketOptions.StartTlsWhenAvailable);
        await client.AuthenticateAsync(_options.User, _options.AppPassword);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}
