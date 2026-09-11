namespace SiteSync.API.Common.Formatters;

/// <summary>
/// Centralized storage formatter and converter.
/// Follows binary conversion (1 GB = 1024 MB).
/// Rules:
/// - If value &lt;= 1024 MB: keep/format as MB (e.g., 100 MB, 1024 MB).
/// - If value &gt; 1024 MB: convert MB to GB (MB / 1024.0) rounded to 2 decimal places.
/// </summary>
public static class StorageFormatter
{
    public static string FormatStorage(int mb)
    {
        if (mb <= 0) return "0 MB";
        if (mb <= 1024) return $"{mb} MB";

        double gb = (double)mb / 1024.0;
        double roundedGb = Math.Round(gb, 2, MidpointRounding.AwayFromZero);
        return $"{roundedGb:0.##} GB";
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return "0 B";
        if (bytes < 1024) return $"{bytes} B";

        double kb = (double)bytes / 1024.0;
        if (kb < 1024.0)
        {
            double roundedKb = Math.Round(kb, 1, MidpointRounding.AwayFromZero);
            return roundedKb == Math.Floor(roundedKb) ? $"{roundedKb:0} KB" : $"{roundedKb:0.#} KB";
        }

        double mb = kb / 1024.0;
        if (mb <= 1024.0)
        {
            double roundedMb = Math.Round(mb, 1, MidpointRounding.AwayFromZero);
            return roundedMb == Math.Floor(roundedMb) ? $"{roundedMb:0} MB" : $"{roundedMb:0.#} MB";
        }

        double gb = mb / 1024.0;
        double roundedGb = Math.Round(gb, 2, MidpointRounding.AwayFromZero);
        return $"{roundedGb:0.##} GB";
    }
}
