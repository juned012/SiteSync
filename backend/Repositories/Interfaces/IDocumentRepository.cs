using SiteSync.API.DTOs.Documents;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(int id);
    Task<IEnumerable<Document>> GetByFilterAsync(int orgId, DocumentFilterDto filter);
    Task<int> GetCountAsync(int orgId, DocumentFilterDto filter);
    Task<int> CreateAsync(Document document);
    Task<bool> UpdateAsync(Document document);
    Task<bool> DeleteAsync(int id);
}
