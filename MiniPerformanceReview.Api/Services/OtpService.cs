using Microsoft.EntityFrameworkCore;
using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;

namespace MiniPerformanceReview.Api.Services;

public interface IOtpService
{
    Task GenerateAndSendAsync(string email);
    Task<bool> VerifyAndResetPasswordAsync(string email, string code, string newPassword);
}

public class OtpService : IOtpService
{
    private readonly AppDbContext _db;
    private readonly IEmailService _email;

    public OtpService(AppDbContext db, IEmailService email)
    {
        _db = db; _email = email;
    }

    public async Task GenerateAndSendAsync(string email)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user == null) return; // do not reveal existence

        var code = new Random().Next(100000, 999999).ToString();
        var otp = new PasswordResetOtp
        {
            UserId = user.UserId,
            Code = code,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };
        _db.PasswordResetOtps.Add(otp);
        await _db.SaveChangesAsync();

        await _email.SendAsync(email, "Password Reset OTP", $"Your OTP code is <b>{code}</b>, valid for 10 minutes.");
    }

    public async Task<bool> VerifyAndResetPasswordAsync(string email, string code, string newPassword)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user == null) return false;

        var otp = await _db.PasswordResetOtps
            .Where(o => o.UserId == user.UserId && !o.Used && o.ExpiresAt > DateTime.UtcNow && o.Code == code)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        if (otp == null) return false;

        otp.Used = true;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _db.SaveChangesAsync();
        return true;
    }
}
