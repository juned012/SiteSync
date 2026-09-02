namespace SiteSync.API.Common;

/// <summary>
/// Unified API response wrapper for all endpoints.
/// Ensures consistent JSON structure across the entire API.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "Success")
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string message)
        => new() { Success = false, Message = message };

    public static ApiResponse<T> Fail(string message, List<string> errors)
        => new() { Success = false, Message = message, Errors = errors };
}

public class PagedResponse<T>
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = "Success";
    public List<T> Data { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 1;

    public static PagedResponse<T> Create(IEnumerable<T> data, int totalCount, int page, int pageSize, string message = "Success")
        => new()
        {
            Success = true,
            Message = message,
            Data = data.ToList(),
            TotalCount = totalCount,
            Page = page <= 0 ? 1 : page,
            PageSize = pageSize <= 0 ? 10 : pageSize
        };
}
