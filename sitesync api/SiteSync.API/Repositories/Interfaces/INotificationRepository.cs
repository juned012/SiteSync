using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface INotificationRepository
{
    Task<IEnumerable<Notification>> GetByUserIdAsync(int userId, int limit = 50);
    Task<int> GetUnreadCountAsync(int userId);
    Task<int> CreateAsync(Notification notification);
    Task<int> CreateBatchAsync(IEnumerable<Notification> notifications);
    Task<bool> MarkAsReadAsync(int id, int userId);
    Task<bool> MarkAllAsReadAsync(int userId);
    Task<bool> DeleteAsync(int id, int userId);
    Task<bool> ClearAllAsync(int userId);
    Task<IEnumerable<Announcement>> GetAnnouncementsAsync(int orgId, string? role = null, int? projectId = null);
    Task<Announcement?> GetAnnouncementByIdAsync(int id);
    Task<int> CreateAnnouncementAsync(Announcement announcement);
    Task<bool> DeleteAnnouncementAsync(int id, int orgId);
}
