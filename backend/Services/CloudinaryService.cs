using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SiteSync.API.Common;

namespace SiteSync.API.Services;

public record CloudinaryUploadResult(
    string SecureUrl,
    string PublicId,
    long FileSizeBytes,
    string FileType,
    string Format
);

public interface ICloudinaryService
{
    Task<CloudinaryUploadResult> UploadAsync(IFormFile file, string folder);
    Task<bool> DeleteAsync(string publicId, string? resourceType = null);
    Task<Stream> DownloadStreamAsync(string fileUrl);
}

public class CloudinaryService : ICloudinaryService
{
    private readonly Cloudinary _cloudinary;
    private readonly IFileCompressorService _compressor;
    private readonly ILogger<CloudinaryService> _logger;

    public CloudinaryService(
        IConfiguration config,
        IFileCompressorService compressor,
        ILogger<CloudinaryService> logger)
    {
        _compressor = compressor;
        _logger = logger;

        var cloudinaryUrl = config["CLOUDINARY_URL"]
            ?? Environment.GetEnvironmentVariable("CLOUDINARY_URL")
            ?? "cloudinary://968948864127272:E6wKH7NAHLYcc38Raay-MjHSTog@gfwmjkyt";

        var cloudName = config["Cloudinary:CloudName"] ?? config["Cloudinary__CloudName"] ?? "gfwmjkyt";
        var apiKey = config["Cloudinary:ApiKey"] ?? config["Cloudinary__ApiKey"] ?? "968948864127272";
        var apiSecret = config["Cloudinary:ApiSecret"] ?? config["Cloudinary__ApiSecret"] ?? "E6wKH7NAHLYcc38Raay-MjHSTog";

        if (!string.IsNullOrWhiteSpace(cloudinaryUrl) && cloudinaryUrl.StartsWith("cloudinary://", StringComparison.OrdinalIgnoreCase))
        {
            _cloudinary = new Cloudinary(cloudinaryUrl) { Api = { Secure = true, Timeout = (int)TimeSpan.FromMinutes(2).TotalMilliseconds } };
        }
        else
        {
            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account) { Api = { Secure = true, Timeout = (int)TimeSpan.FromMinutes(2).TotalMilliseconds } };
        }
    }

    public async Task<CloudinaryUploadResult> UploadAsync(IFormFile file, string folder)
    {
        if (file == null || file.Length == 0)
            throw new BadRequestException("No file was provided for upload.");

        if (file.Length > 50 * 1024 * 1024)
            throw new BadRequestException("File size exceeds maximum upload limit of 50 MB.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

        // Block dangerous executable scripts
        var blockedExtensions = new HashSet<string> { ".exe", ".bat", ".cmd", ".sh", ".vbs", ".msi", ".dll", ".bin", ".scr", ".jar", ".com", ".pif", ".cpl", ".iso" };
        if (blockedExtensions.Contains(ext))
        {
            throw new BadRequestException($"File format '{ext}' is not supported for upload.");
        }

        var pureImageExtensions = new HashSet<string> { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".svg" };
        var isPureImage = pureImageExtensions.Contains(ext);
        var isPdf = ext == ".pdf";

        // 1. Perform smart, lossless/perceptual compression before upload
        var (compressedStream, detectedContentType, originalSize, compressedSize) = await _compressor.CompressAsync(file);

        using (compressedStream)
        {
            if (isPureImage || isPdf)
            {
                var uploadParams = new ImageUploadParams
                {
                    File = new FileDescription(file.FileName, compressedStream),
                    Folder = folder,
                    UseFilename = true,
                    UniqueFilename = true,
                    Overwrite = false,
                    AccessMode = "public"
                };

                // Enable dynamic quality & format delivery optimization on Cloudinary CDN for pure images
                if (isPureImage)
                {
                    uploadParams.Transformation = new Transformation().Quality("auto:good").FetchFormat("auto");
                }

                var uploadResult = await _cloudinary.UploadAsync(uploadParams);
                if (uploadResult.Error != null)
                {
                    _logger.LogError("Cloudinary Image Upload Error: {Error}", uploadResult.Error.Message);
                    throw new BadRequestException($"Cloud upload failed: {uploadResult.Error.Message}");
                }

                var finalUrl = uploadResult.SecureUrl?.AbsoluteUri ?? uploadResult.Url?.AbsoluteUri ?? string.Empty;

                var contentType = ext == ".pdf" ? "application/pdf" : detectedContentType;

                return new CloudinaryUploadResult(
                    finalUrl,
                    uploadResult.PublicId,
                    uploadResult.Bytes > 0 ? uploadResult.Bytes : compressedSize,
                    contentType,
                    uploadResult.Format ?? ext.TrimStart('.')
                );
            }
            else
            {
                // PDF, DWG, DXF, CAD, RVT, IFC, DOCX, XLSX, PPTX, CSV, TXT, ZIP, RAR, 7Z, etc.
                var rawUploadParams = new RawUploadParams
                {
                    File = new FileDescription(file.FileName, compressedStream),
                    Folder = folder,
                    UseFilename = true,
                    UniqueFilename = true,
                    Overwrite = false,
                    AccessMode = "public"
                };

                var uploadResult = await _cloudinary.UploadAsync(rawUploadParams);
                if (uploadResult.Error != null)
                {
                    _logger.LogError("Cloudinary Raw Upload Error: {Error}", uploadResult.Error.Message);
                    throw new BadRequestException($"Cloud upload failed: {uploadResult.Error.Message}");
                }

                var finalUrl = uploadResult.SecureUrl?.AbsoluteUri ?? uploadResult.Url?.AbsoluteUri ?? string.Empty;
                var contentType = ext == ".pdf" ? "application/pdf" : (file.ContentType ?? "application/octet-stream");

                return new CloudinaryUploadResult(
                    finalUrl,
                    uploadResult.PublicId,
                    uploadResult.Bytes > 0 ? uploadResult.Bytes : compressedSize,
                    contentType,
                    uploadResult.Format ?? ext.TrimStart('.')
                );
            }
        }
    }

    public async Task<Stream> DownloadStreamAsync(string fileUrl)
    {
        if (string.IsNullOrWhiteSpace(fileUrl))
            throw new BadRequestException("Invalid file URL.");

        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(2) };

        // 1. Try direct fetch
        try
        {
            var response = await http.GetAsync(fileUrl, HttpCompletionOption.ResponseHeadersRead);
            if (response.IsSuccessStatusCode)
            {
                var ms = new MemoryStream();
                await response.Content.CopyToAsync(ms);
                ms.Position = 0;
                return ms;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Direct fetch failed for {Url}", fileUrl);
        }

        // 2. Extract publicId and try Cloudinary DownloadPrivate API URL
        try
        {
            var uri = new Uri(fileUrl);
            var isRaw = fileUrl.Contains("/raw/", StringComparison.OrdinalIgnoreCase);
            var segments = uri.AbsolutePath.Split('/');
            var uploadIdx = Array.FindIndex(segments, s => s.Equals("upload", StringComparison.OrdinalIgnoreCase));
            if (uploadIdx >= 0 && segments.Length > uploadIdx + 2)
            {
                var relevantSegments = segments.Skip(uploadIdx + 2);
                var publicIdWithExt = string.Join("/", relevantSegments);
                var publicIdWithoutExt = Path.ChangeExtension(publicIdWithExt, null) ?? publicIdWithExt;
                var ext = Path.GetExtension(publicIdWithExt).TrimStart('.');

                // Try DownloadPrivate with publicId
                var dlPrivateUrl = _cloudinary.DownloadPrivate(publicIdWithExt, attachment: false, type: "upload", resourceType: isRaw ? "raw" : "image");
                var dlResp = await http.GetAsync(dlPrivateUrl, HttpCompletionOption.ResponseHeadersRead);
                if (dlResp.IsSuccessStatusCode)
                {
                    var ms = new MemoryStream();
                    await dlResp.Content.CopyToAsync(ms);
                    ms.Position = 0;
                    return ms;
                }

                // Try without extension in publicId + format parameter
                var dlPrivateUrl2 = _cloudinary.DownloadPrivate(publicIdWithoutExt, attachment: false, format: ext, type: "upload", resourceType: isRaw ? "raw" : "image");
                var dlResp2 = await http.GetAsync(dlPrivateUrl2, HttpCompletionOption.ResponseHeadersRead);
                if (dlResp2.IsSuccessStatusCode)
                {
                    var ms = new MemoryStream();
                    await dlResp2.Content.CopyToAsync(ms);
                    ms.Position = 0;
                    return ms;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "DownloadPrivate failed for {Url}", fileUrl);
        }

        // 3. If a legacy image/upload PDF returned 401 on direct binary fetch, fallback to fetching jpg render from Cloudinary
        if (fileUrl.Contains("/image/upload/") && fileUrl.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var jpgUrl = fileUrl.Substring(0, fileUrl.Length - 4) + ".jpg";
                var jpgResp = await http.GetAsync(jpgUrl, HttpCompletionOption.ResponseHeadersRead);
                if (jpgResp.IsSuccessStatusCode)
                {
                    var ms = new MemoryStream();
                    await jpgResp.Content.CopyToAsync(ms);
                    ms.Position = 0;
                    return ms;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Fallback jpg fetch failed for {Url}", fileUrl);
            }
        }

        throw new BadRequestException("Could not fetch asset from Cloudinary CDN.");
    }

    public async Task<bool> DeleteAsync(string publicId, string? resourceType = null)
    {
        if (string.IsNullOrWhiteSpace(publicId)) return false;

        try
        {
            var rType = resourceType?.ToLowerInvariant() switch
            {
                "raw" => ResourceType.Raw,
                "video" => ResourceType.Video,
                _ => ResourceType.Image
            };

            var delParams = new DeletionParams(publicId) { ResourceType = rType };
            var result = await _cloudinary.DestroyAsync(delParams);
            if (result.Result != "ok" && rType != ResourceType.Raw)
            {
                // Try as raw if image deletion didn't find the resource
                delParams = new DeletionParams(publicId) { ResourceType = ResourceType.Raw };
                result = await _cloudinary.DestroyAsync(delParams);
            }

            return result.Result == "ok";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete Cloudinary asset {PublicId}", publicId);
            return false;
        }
    }
}
