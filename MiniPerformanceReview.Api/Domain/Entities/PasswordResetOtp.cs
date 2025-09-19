namespace MiniPerformanceReview.Api.Domain.Entities;

public class PasswordResetOtp
{
    public int PasswordResetOtpId { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = default!;
    public string Code { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public bool Used { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
