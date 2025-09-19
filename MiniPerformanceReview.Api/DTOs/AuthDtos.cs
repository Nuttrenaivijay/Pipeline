namespace MiniPerformanceReview.Api.DTOs
{
    public record RegisterRequest(string FullName, string Email, string Password, string Role);
    public record LoginRequest(string Email, string Password);
    public record AuthResponse(string Token, DateTime ExpiresAt, int UserId, string FullName, string Email, string Role);
    public record RequestPasswordResetDto(string Email);
    public record VerifyOtpResetDto(string Email, string Otp, string NewPassword);
}
