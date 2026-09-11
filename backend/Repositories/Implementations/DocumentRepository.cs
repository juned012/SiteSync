using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Documents;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class DocumentRepository : IDocumentRepository
{
    private readonly IDbConnectionFactory _db;
    public DocumentRepository(IDbConnectionFactory db) => _db = db;

    public async Task<Document?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Document>(@"
            SELECT d.*, p.Name AS ProjectName, u.FullName AS UploadedByName
            FROM Documents d LEFT JOIN Projects p ON p.Id = d.ProjectId
            LEFT JOIN Users u ON u.Id = d.UploadedBy WHERE d.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<Document>> GetByFilterAsync(int orgId, DocumentFilterDto filter)
    {
        using var conn = _db.Create();
        var whereOrg = orgId > 0 ? "WHERE d.OrgId = @OrgId" : "WHERE 1=1";
        var sql = $@"SELECT d.*, p.Name AS ProjectName, u.FullName AS UploadedByName
                    FROM Documents d LEFT JOIN Projects p ON p.Id = d.ProjectId
                    LEFT JOIN Users u ON u.Id = d.UploadedBy
                    {whereOrg}" + BuildWhere(filter) + " ORDER BY d.CreatedAt DESC";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<Document>(sql, new { 
            OrgId = orgId, 
            filter.ProjectId, 
            filter.Category, 
            filter.RelatedEntity, 
            filter.RelatedEntityId, 
            filter.Search,
            PageSize = filter.PageSize,
            Offset = offset
        });
    }

    public async Task<int> GetCountAsync(int orgId, DocumentFilterDto filter)
    {
        using var conn = _db.Create();
        var whereOrg = orgId > 0 ? "WHERE d.OrgId = @OrgId" : "WHERE 1=1";
        var sql = $"SELECT COUNT(*) FROM Documents d {whereOrg}" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, filter.ProjectId, filter.Category, filter.RelatedEntity, filter.RelatedEntityId, filter.Search });
    }

    public async Task<int> CreateAsync(Document document)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Documents (OrgId, ProjectId, RelatedEntity, RelatedEntityId, FileName, FileUrl, FileType, FileSizeBytes, Category, UploadedBy)
            VALUES (@OrgId, @ProjectId, @RelatedEntity, @RelatedEntityId, @FileName, @FileUrl, @FileType, @FileSizeBytes, @Category, @UploadedBy)
            RETURNING Id", document);
    }

    public async Task<bool> UpdateAsync(Document document)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE Documents
            SET FileName = @FileName,
                FileUrl = @FileUrl,
                FileType = @FileType,
                FileSizeBytes = @FileSizeBytes,
                Category = @Category,
                ProjectId = @ProjectId,
                RelatedEntity = @RelatedEntity,
                RelatedEntityId = @RelatedEntityId
            WHERE Id = @Id", document) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM Documents WHERE Id = @Id", new { Id = id }) > 0;
    }

    private static string BuildWhere(DocumentFilterDto f)
    {
        var w = "";
        if (f.ProjectId.HasValue) w += " AND d.ProjectId = @ProjectId";
        if (!string.IsNullOrEmpty(f.Category)) w += " AND d.Category = @Category";
        if (!string.IsNullOrEmpty(f.RelatedEntity)) w += " AND d.RelatedEntity = @RelatedEntity";
        if (f.RelatedEntityId.HasValue) w += " AND d.RelatedEntityId = @RelatedEntityId";
        if (!string.IsNullOrEmpty(f.Search)) w += " AND d.FileName ILIKE '%' || @Search || '%'";
        return w;
    }
}
