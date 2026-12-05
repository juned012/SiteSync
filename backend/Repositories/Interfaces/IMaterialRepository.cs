using SiteSync.API.DTOs.Materials;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IMaterialRepository
{
    Task<Material?> GetByIdAsync(int id);
    Task<IEnumerable<Material>> GetByFilterAsync(int orgId, MaterialFilterDto filter);
    Task<int> GetCountAsync(int orgId, MaterialFilterDto filter);
    Task<int> CreateAsync(Material material);
    Task<bool> UpdateAsync(Material material);
    Task<bool> DeleteAsync(int id);
    Task<bool> UpdateStockAsync(int id, decimal quantity);
    Task<IEnumerable<StockMovement>> GetMovementsAsync(int materialId);
    Task<IEnumerable<StockMovement>> GetAllMovementsAsync(int orgId);
    Task<int> CreateMovementAsync(StockMovement movement);
    Task<int> GetLowStockCountAsync(int orgId);
    Task<IEnumerable<Material>> GetLowStockAsync(int orgId);
    Task<string> GenerateNextMaterialCodeAsync(int orgId);
}

public interface IMaterialRequestRepository
{
    Task<MaterialRequest?> GetByIdAsync(int id);
    Task<IEnumerable<MaterialRequest>> GetByFilterAsync(int orgId, MaterialRequestFilterDto filter);
    Task<int> GetCountAsync(int orgId, MaterialRequestFilterDto filter);
    Task<int> CreateAsync(MaterialRequest request);
    Task<bool> UpdateAsync(MaterialRequest request);
    Task<bool> UpdateStatusAsync(int id, string status, int? reviewedBy, string? remarks, decimal? issuedQty, DateTime? issuedDate);
    Task<bool> DeleteAsync(int id);
    Task<int> GetPendingCountAsync(int orgId);
}
