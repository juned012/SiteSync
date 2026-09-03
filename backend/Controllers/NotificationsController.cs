using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Notifications;
using SiteSync.API.Services;
using SiteSync.API.Authorization;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(INotificationService notificationService, ICurrentUserService currentUser)
    {
        _notificationService = notificationService; _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyNotifications([FromQuery] int limit = 50)
    {
        var items = await _notificationService.GetMyNotificationsAsync(limit, _currentUser);
        return Ok(ApiResponse<IEnumerable<NotificationResponseDto>>.Ok(items));
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var count = await _notificationService.GetUnreadCountAsync(_currentUser);
        return Ok(ApiResponse<int>.Ok(count));
    }

    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        await _notificationService.MarkAsReadAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Marked as read"));
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        await _notificationService.MarkAllAsReadAsync(_currentUser);
        return Ok(ApiResponse<string>.Ok("", "All notifications marked as read"));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteNotification(int id)
    {
        await _notificationService.DeleteNotificationAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Notification deleted"));
    }

    [HttpDelete("clear-all")]
    public async Task<IActionResult> ClearAllNotifications()
    {
        await _notificationService.ClearAllNotificationsAsync(_currentUser);
        return Ok(ApiResponse<string>.Ok("", "All notifications cleared"));
    }

    [HttpGet("announcements")]
    public async Task<IActionResult> GetAnnouncements()
    {
        var items = await _notificationService.GetAnnouncementsAsync(_currentUser);
        return Ok(ApiResponse<IEnumerable<AnnouncementResponseDto>>.Ok(items));
    }

    [HttpPost("announcements")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> CreateAnnouncement([FromBody] CreateAnnouncementDto dto)
    {
        var id = await _notificationService.CreateAnnouncementAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<int>.Ok(id, "Announcement broadcasted successfully"));
    }

    [HttpDelete("announcements/{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        await _notificationService.DeleteAnnouncementAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Announcement deleted successfully"));
    }
}
