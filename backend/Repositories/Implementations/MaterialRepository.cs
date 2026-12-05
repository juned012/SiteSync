using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Materials;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class MaterialRepository : IMaterialRepository
{
    private readonly IDbConnectionFactory _db;
    public MaterialRepository(IDbConnectionFactory db) => _db = db;

    public async Task<Material?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Material>("SELECT * FROM Materials WHERE Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<Material>> GetByFilterAsync(int orgId, MaterialFilterDto filter)
    {
        using var conn = _db.Create();
        var offset = (filter.Page - 1) * filter.PageSize;
        var sql = "SELECT * FROM Materials WHERE OrgId = @OrgId" + BuildWhere(filter) + " ORDER BY Name LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<Material>(sql, new { OrgId = orgId, filter.Category, filter.IsActive, filter.Search, PageSize = filter.PageSize, Offset = offset });
    }

    public async Task<int> GetCountAsync(int orgId, MaterialFilterDto filter)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Materials WHERE OrgId = @OrgId" + BuildWhere(filter),
            new { OrgId = orgId, filter.Category, filter.IsActive, filter.Search });
    }

    public async Task<int> CreateAsync(Material material)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Materials (OrgId, Name, MaterialCode, Category, Unit, AvailableQty, MinStockLevel, UnitPrice, Supplier, StorageLocation)
            VALUES (@OrgId, @Name, @MaterialCode, @Category, @Unit, @AvailableQty, @MinStockLevel, @UnitPrice, @Supplier, @StorageLocation)
            RETURNING Id", material);
    }

    public async Task<bool> UpdateAsync(Material material)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE Materials SET Name = @Name, MaterialCode = @MaterialCode, Category = @Category,
                Unit = @Unit, AvailableQty = @AvailableQty, MinStockLevel = @MinStockLevel,
                UnitPrice = @UnitPrice, Supplier = @Supplier, StorageLocation = @StorageLocation,
                IsActive = @IsActive, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", material) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM Materials WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<bool> UpdateStockAsync(int id, decimal quantity)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "UPDATE Materials SET AvailableQty = @Qty, UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @Id",
            new { Id = id, Qty = quantity }) > 0;
    }

    public async Task<IEnumerable<StockMovement>> GetMovementsAsync(int materialId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<StockMovement>(@"
            SELECT sm.*, m.Name AS MaterialName, p.Name AS ProjectName, u.FullName AS MovedByName
            FROM StockMovements sm
            INNER JOIN Materials m ON m.Id = sm.MaterialId
            LEFT JOIN Projects p ON p.Id = sm.ProjectId
            LEFT JOIN Users u ON u.Id = sm.MovedBy
            WHERE sm.MaterialId = @MaterialId ORDER BY sm.CreatedAt DESC",
            new { MaterialId = materialId });
    }

    public async Task<IEnumerable<StockMovement>> GetAllMovementsAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<StockMovement>(@"
            SELECT sm.*, m.Name AS MaterialName, p.Name AS ProjectName, u.FullName AS MovedByName
            FROM StockMovements sm
            INNER JOIN Materials m ON m.Id = sm.MaterialId
            LEFT JOIN Projects p ON p.Id = sm.ProjectId
            LEFT JOIN Users u ON u.Id = sm.MovedBy
            WHERE m.OrgId = @OrgId ORDER BY sm.CreatedAt DESC LIMIT 100",
            new { OrgId = orgId });
    }

    public async Task<int> CreateMovementAsync(StockMovement movement)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO StockMovements (MaterialId, ProjectId, MovementType, Quantity, Notes, MovedBy)
            VALUES (@MaterialId, @ProjectId, @MovementType, @Quantity, @Notes, @MovedBy)
            RETURNING Id", movement);
    }

    public async Task<int> GetLowStockCountAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Materials WHERE OrgId = @OrgId AND IsActive = TRUE AND AvailableQty <= MinStockLevel AND MinStockLevel > 0",
            new { OrgId = orgId });
    }

    public async Task<IEnumerable<Material>> GetLowStockAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<Material>(
            "SELECT * FROM Materials WHERE OrgId = @OrgId AND IsActive = TRUE AND AvailableQty <= MinStockLevel AND MinStockLevel > 0 ORDER BY Name",
            new { OrgId = orgId });
    }

    private static string BuildWhere(MaterialFilterDto f)
    {
        var w = "";
        if (!string.IsNullOrEmpty(f.Category)) w += " AND Category = @Category";
        if (f.IsActive.HasValue) w += " AND IsActive = @IsActive";
        if (f.LowStock == true) w += " AND AvailableQty <= MinStockLevel AND MinStockLevel > 0";
        if (!string.IsNullOrEmpty(f.Search)) w += " AND (Name ILIKE '%' || @Search || '%' OR MaterialCode ILIKE '%' || @Search || '%')";
        return w;
    }

    public async Task<string> GenerateNextMaterialCodeAsync(int orgId)
    {
        using var conn = _db.Create();
        var year = DateTime.UtcNow.Year;
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var rng = new Random();
        string code;
        int exists;

        do
        {
            var randPart = new string(Enumerable.Range(0, 4).Select(_ => chars[rng.Next(chars.Length)]).ToArray());
            code = $"MAT-{year}-{randPart}";
            exists = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Materials WHERE OrgId = @OrgId AND MaterialCode = @Code",
                new { OrgId = orgId, Code = code });
        } while (exists > 0);

        return code;
    }
}

public class MaterialRequestRepository : IMaterialRequestRepository
{
    private readonly IDbConnectionFactory _db;
    public MaterialRequestRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT mr.*, m.Name AS MaterialName, m.MaterialCode AS MaterialCode, m.Unit AS Unit,
               p.Name AS ProjectName, rb.FullName AS RequestedByName, rv.FullName AS ReviewedByName
        FROM MaterialRequests mr
        INNER JOIN Materials m ON m.Id = mr.MaterialId
        INNER JOIN Projects p ON p.Id = mr.ProjectId
        INNER JOIN Users rb ON rb.Id = mr.RequestedBy
        LEFT JOIN Users rv ON rv.Id = mr.ReviewedBy";

    public async Task<MaterialRequest?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<MaterialRequest>(BaseSelect + " WHERE mr.Id = @Id", new { Id = id });
    }

    private static string BuildRequestWhere(MaterialRequestFilterDto filter)
    {
        var w = "";
        if (filter.ProjectId.HasValue) w += " AND mr.ProjectId = @ProjectId";
        if (!string.IsNullOrEmpty(filter.Status)) w += " AND mr.Status = @Status";
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            w += @" AND (
                m.Name ILIKE '%' || @Search || '%'
                OR COALESCE(m.MaterialCode, '') ILIKE '%' || @Search || '%'
                OR p.Name ILIKE '%' || @Search || '%'
                OR COALESCE(mr.Reason, '') ILIKE '%' || @Search || '%'
                OR rb.FullName ILIKE '%' || @Search || '%'
            )";
        }
        return w;
    }

    public async Task<IEnumerable<MaterialRequest>> GetByFilterAsync(int orgId, MaterialRequestFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BaseSelect + " WHERE mr.OrgId = @OrgId" + BuildRequestWhere(filter) + " ORDER BY mr.CreatedAt DESC";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<MaterialRequest>(sql, new { 
            OrgId = orgId, 
            filter.ProjectId, 
            filter.Status,
            Search = filter.Search?.Trim(),
            PageSize = filter.PageSize,
            Offset = offset
        });
    }

    public async Task<int> GetCountAsync(int orgId, MaterialRequestFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = @"
            SELECT COUNT(*)
            FROM MaterialRequests mr
            INNER JOIN Materials m ON m.Id = mr.MaterialId
            INNER JOIN Projects p ON p.Id = mr.ProjectId
            INNER JOIN Users rb ON rb.Id = mr.RequestedBy
            WHERE mr.OrgId = @OrgId" + BuildRequestWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            OrgId = orgId,
            filter.ProjectId,
            filter.Status,
            Search = filter.Search?.Trim()
        });
    }

    public async Task<int> CreateAsync(MaterialRequest request)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO MaterialRequests (OrgId, ProjectId, MaterialId, RequestedQty, Reason, Status, RequestedBy)
            VALUES (@OrgId, @ProjectId, @MaterialId, @RequestedQty, @Reason, @Status, @RequestedBy)
            RETURNING Id", request);
    }

    public async Task<bool> UpdateAsync(MaterialRequest request)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE MaterialRequests
            SET ProjectId = @ProjectId, MaterialId = @MaterialId, RequestedQty = @RequestedQty,
                Reason = @Reason, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", request) > 0;
    }

    public async Task<bool> UpdateStatusAsync(int id, string status, int? reviewedBy, string? remarks, decimal? issuedQty, DateTime? issuedDate)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE MaterialRequests SET Status = @Status, ReviewedBy = @ReviewedBy,
                ReviewRemarks = @Remarks, IssuedQty = @IssuedQty, IssuedDate = @IssuedDate,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id",
            new { Id = id, Status = status, ReviewedBy = reviewedBy, Remarks = remarks, IssuedQty = issuedQty, IssuedDate = issuedDate }) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM MaterialRequests WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<int> GetPendingCountAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM MaterialRequests WHERE OrgId = @OrgId AND Status = 'PENDING'",
            new { OrgId = orgId });
    }
}
