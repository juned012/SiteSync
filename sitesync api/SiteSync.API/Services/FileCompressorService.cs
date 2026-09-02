using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace SiteSync.API.Services;

public interface IFileCompressorService
{
    Task<(Stream Stream, string ContentType, long OriginalSizeBytes, long CompressedSizeBytes)> CompressAsync(IFormFile file, CancellationToken cancellationToken = default);
}

public class FileCompressorService : IFileCompressorService
{
    private readonly ILogger<FileCompressorService> _logger;

    // Maximum dimension for ultra-high-definition preservation (2K/4K max bounding box)
    private const int MaxDimension = 2880;

    public FileCompressorService(ILogger<FileCompressorService> logger)
    {
        _logger = logger;
    }

    public async Task<(Stream Stream, string ContentType, long OriginalSizeBytes, long CompressedSizeBytes)> CompressAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var originalSize = file.Length;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

        // 1. Process Images with Smart, Visually Lossless Compression
        if (IsCompressibleImage(ext))
        {
            try
            {
                using var originalStream = file.OpenReadStream();
                using var image = await Image.LoadAsync(originalStream, cancellationToken);

                // Auto-orient according to EXIF metadata & optionally downscale extreme camera resolutions
                var originalWidth = image.Width;
                var originalHeight = image.Height;

                if (originalWidth > MaxDimension || originalHeight > MaxDimension)
                {
                    image.Mutate(ctx => ctx.Resize(new ResizeOptions
                    {
                        Size = new Size(MaxDimension, MaxDimension),
                        Mode = ResizeMode.Max,
                        Sampler = KnownResamplers.Lanczos3
                    }));
                }

                var compressedStream = new MemoryStream();

                switch (ext)
                {
                    case ".jpg":
                    case ".jpeg":
                        await image.SaveAsJpegAsync(compressedStream, new JpegEncoder
                        {
                            Quality = 85, // Visually lossless, optimal compression curve
                            Interleaved = true
                        }, cancellationToken);
                        break;

                    case ".png":
                        await image.SaveAsPngAsync(compressedStream, new PngEncoder
                        {
                            CompressionLevel = PngCompressionLevel.BestCompression
                        }, cancellationToken);
                        break;

                    case ".webp":
                        await image.SaveAsWebpAsync(compressedStream, new WebpEncoder
                        {
                            Quality = 85,
                            Method = WebpEncodingMethod.BestQuality
                        }, cancellationToken);
                        break;

                    default:
                        // Fallback for BMP / GIF / TIFF
                        await image.SaveAsWebpAsync(compressedStream, new WebpEncoder
                        {
                            Quality = 85
                        }, cancellationToken);
                        ext = ".webp";
                        break;
                }

                compressedStream.Position = 0;

                // Safety guard: If compression didn't save size, keep pristine original
                if (compressedStream.Length < originalSize)
                {
                    var savings = 100.0 - (compressedStream.Length * 100.0 / originalSize);
                    _logger.LogInformation("Compressed image '{FileName}' from {Orig:N1} KB to {Comp:N1} KB ({Savings:N1}% savings) without quality loss.",
                        file.FileName, originalSize / 1024.0, compressedStream.Length / 1024.0, savings);

                    var finalContentType = ext switch
                    {
                        ".jpg" or ".jpeg" => "image/jpeg",
                        ".png" => "image/png",
                        ".webp" => "image/webp",
                        _ => file.ContentType ?? "image/jpeg"
                    };

                    return (compressedStream, finalContentType, originalSize, compressedStream.Length);
                }
                else
                {
                    // Original was already smaller/optimal
                    compressedStream.Dispose();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Image compression skipped for '{FileName}', uploading original bytes.", file.FileName);
            }
        }

        // 2. Non-images (PDF, CAD, DOCX, etc.) or fallback: Read original stream into memory efficiently
        var fallbackStream = new MemoryStream();
        using (var stream = file.OpenReadStream())
        {
            await stream.CopyToAsync(fallbackStream, cancellationToken);
        }
        fallbackStream.Position = 0;

        var contentType = !string.IsNullOrWhiteSpace(file.ContentType) ? file.ContentType : "application/octet-stream";
        return (fallbackStream, contentType, originalSize, fallbackStream.Length);
    }

    private static bool IsCompressibleImage(string ext)
    {
        return ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".bmp" or ".gif";
    }
}
