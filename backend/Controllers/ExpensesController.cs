using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Expenses;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("expenses")]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;
    private readonly ICurrentUserService _currentUser;

    public ExpensesController(IExpenseService expenseService, ICurrentUserService currentUser)
    {
        _expenseService = expenseService; _currentUser = currentUser;
    }

    [HttpGet]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> GetAll([FromQuery] ExpenseFilterDto filter)
    {
        var (items, total) = await _expenseService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<ExpenseResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("summary")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> GetSummary([FromQuery] int? projectId)
    {
        var summary = await _expenseService.GetSummaryAsync(projectId, _currentUser);
        return Ok(ApiResponse<ExpenseSummaryDto>.Ok(summary));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> GetById(int id)
    {
        var expense = await _expenseService.GetByIdAsync(id, _currentUser);
        return Ok(ApiResponse<ExpenseResponseDto>.Ok(expense));
    }

    [HttpPost]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreateExpenseDto dto)
    {
        var expense = await _expenseService.CreateAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<ExpenseResponseDto>.Ok(expense, "Expense recorded"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateExpenseDto dto)
    {
        await _expenseService.UpdateAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Expense updated"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _expenseService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Expense deleted"));
    }
}
