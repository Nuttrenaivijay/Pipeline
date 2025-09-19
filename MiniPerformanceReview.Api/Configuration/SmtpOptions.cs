namespace MiniPerformanceReview.Api.Configuration;

public class SmtpOptions
{
    public string Host { get; set; } = default!;
    public int Port { get; set; }
    public bool UseStartTls { get; set; }
    public string FromName { get; set; } = default!;
    public string FromEmail { get; set; } = default!;
    public string User { get; set; } = default!;
    public string AppPassword { get; set; } = default!;
}
