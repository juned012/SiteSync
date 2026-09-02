using SiteSync.API.DTOs.Payments;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(int id);
    Task<IEnumerable<Payment>> GetByFilterAsync(int orgId, PaymentFilterDto filter);
    Task<int> GetCountAsync(int orgId, PaymentFilterDto filter);
    Task<int> CreateAsync(Payment payment);
    Task<bool> DeleteAsync(int id);
    Task<decimal> GetTotalPaidToUserAsync(int userId, DateTime startDate, DateTime endDate);
    Task<decimal> GetAdvancePaidToUserAsync(int userId, DateTime startDate, DateTime endDate);
    Task<IEnumerable<WageSummaryDto>> GetWageSummaryAsync(int orgId, DateTime startDate, DateTime endDate, int? projectId = null);
}
