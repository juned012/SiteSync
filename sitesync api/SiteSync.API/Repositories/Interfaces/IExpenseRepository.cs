using SiteSync.API.DTOs.Expenses;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(int id);
    Task<IEnumerable<Expense>> GetByFilterAsync(int orgId, ExpenseFilterDto filter);
    Task<int> GetCountAsync(int orgId, ExpenseFilterDto filter);
    Task<int> CreateAsync(Expense expense);
    Task<bool> UpdateAsync(Expense expense);
    Task<bool> DeleteAsync(int id);
    Task<ExpenseSummaryDto> GetSummaryAsync(int orgId, int? projectId = null);
    Task<decimal> GetTotalByProjectAsync(int projectId);
    Task<decimal> GetMonthlyTotalAsync(int orgId, DateTime month);
}
