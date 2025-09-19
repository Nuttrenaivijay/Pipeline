using MiniPerformanceReview.Api.Data;
using MiniPerformanceReview.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MiniPerformanceReview.Api.Services;

public interface INotificationService
{
    Task ToUser(int userId, string message);
    Task<List<Notification>> GetForUserAsync(int userId);
    Task MarkReadAsync(int userId, int notificationId);
}

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    private readonly IEmailService _email;

    public NotificationService(AppDbContext db, IEmailService email)
    {
        _db = db; _email = email;
    }

    public async Task ToUser(int userId, string message)
    {
        var notif = new Notification { UserId = userId, Message = message };
        _db.Notifications.Add(notif);
        await _db.SaveChangesAsync();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user != null) await _email.SendAsync(user.Email, "Notification", message);
    }

    public Task<List<Notification>> GetForUserAsync(int userId) =>
        _db.Notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).ToListAsync();

    public async Task MarkReadAsync(int userId, int notificationId)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.NotificationId == notificationId && x.UserId == userId);
        if (n == null) return;
        n.IsRead = true;
        await _db.SaveChangesAsync();
    }
}
