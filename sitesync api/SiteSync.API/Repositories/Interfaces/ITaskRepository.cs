using SiteSync.API.DTOs.Tasks;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(int id);
    Task<IEnumerable<TaskItem>> GetByFilterAsync(int orgId, TaskFilterDto filter);
    Task<int> GetCountAsync(int orgId, TaskFilterDto filter);
    Task<int> CreateAsync(TaskItem task);
    Task<bool> UpdateAsync(TaskItem task);
    Task<bool> UpdateStatusAsync(int id, string status, int? progress);
    Task<bool> DeleteAsync(int id);
    Task<IEnumerable<TaskComment>> GetCommentsAsync(int taskId);
    Task<int> AddCommentAsync(TaskComment comment);
    Task<int> GetOverdueCountAsync(int orgId, int? userId = null);
}
