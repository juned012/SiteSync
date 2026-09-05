using SiteSync.API.DTOs.Users;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> FindByUsernameOrEmailAsync(string identifier);
    Task<User?> GetByIdAsync(int id);
    Task<IEnumerable<User>> GetAllAsync(UserFilterDto filter);
    Task<int> GetCountAsync(UserFilterDto filter);
    Task<IEnumerable<User>> GetByOrgIdAsync(int orgId, UserFilterDto? filter = null);
    Task<int> CreateAsync(User user);
    Task<bool> UpdateAsync(User user);
    Task<bool> UpdatePasswordAsync(int userId, string passwordHash, bool mustChange = false);
    Task<bool> UpdateStatusAsync(int userId, bool isActive);
    Task<bool> UpdateLastLoginAsync(int userId);
    Task<bool> DeleteAsync(int id);
    Task<bool> UsernameExistsAsync(string username, int? excludeUserId = null);
    Task<bool> EmailExistsAsync(string email, int? excludeUserId = null);
    Task<bool> PhoneExistsAsync(string phone, int? excludeUserId = null);
    Task<string> GenerateEmployeeIdAsync(int orgId);
    Task<IEnumerable<User>> GetByProjectIdAsync(int projectId);
}
