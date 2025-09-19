using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniPerformanceReview.Api.DTOs;
using MiniPerformanceReview.Api.Services;

namespace MiniPerformanceReview.Api.Controllers;

[ApiController]
[Route("api/common")]
[Authorize]
public class CommonController : ControllerBase
{
    private readonly INotificationService _notif;
    private readonly ICurrentUserAccessor _current;

    public CommonController(INotificationService notif, ICurrentUserAccessor current)
    {
        _notif = notif; _current = current;
    }

    [HttpPost("logout")]
    public ActionResult<ApiResponse<string>> Logout()
    {
        // For JWT, client-side token discard. Optionally track blacklist or token versioning.
        return Ok(ApiResponse<string>.Ok("Logged out"));
    }

    [HttpGet("notifications")]
    public async Task<ActionResult<ApiResponse<IEnumerable<NotificationDto>>>> Notifications()
    {
        var list = (await _notif.GetForUserAsync(_current.UserId!.Value))
            .Select(n => new NotificationDto(n.NotificationId, n.Message, n.IsRead, n.CreatedAt))
            .ToList();
        return Ok(ApiResponse<IEnumerable<NotificationDto>>.Ok(list));
    }

    [HttpPost("notifications/{id}/read")]
    public async Task<ActionResult<ApiResponse<string>>> MarkRead([FromRoute] int id)
    {
        await _notif.MarkReadAsync(_current.UserId!.Value, id);
        return Ok(ApiResponse<string>.Ok("Notification marked as read"));
    }
}
