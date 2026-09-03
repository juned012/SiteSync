using Npgsql;
using System.Data;

namespace SiteSync.API.Data;

/// <summary>
/// Helper to handle both URL-style (postgresql://user:pass@host:port/dbname)
/// and ADO.NET style (Host=...;Port=...;Database=...;Username=...;Password=...) connection strings,
/// including automatic SSL configuration for cloud databases (Supabase, Render, etc.).
/// </summary>
public static class PostgresConnectionHelper
{
    public static string NormalizeConnectionString(string rawConnStr)
    {
        if (string.IsNullOrWhiteSpace(rawConnStr)) return rawConnStr;

        var trimmed = rawConnStr.Trim();
        if (trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var uri = new Uri(trimmed);
                var userInfo = uri.UserInfo.Split(':');
                var user = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : "postgres";
                var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
                var host = string.IsNullOrWhiteSpace(uri.Host) ? "localhost" : uri.Host;
                var port = uri.Port > 0 ? uri.Port : 5432;
                var db = uri.AbsolutePath.TrimStart('/');

                var builder = new NpgsqlConnectionStringBuilder
                {
                    Host = host,
                    Port = port,
                    Database = string.IsNullOrWhiteSpace(db) ? "postgres" : db,
                    Username = user,
                    Password = pass,
                    IncludeErrorDetail = true,
                    Pooling = true,
                    Timeout = 30,
                    CommandTimeout = 60,
                    KeepAlive = 30
                };

                // Cloud-hosted databases (Supabase, Render, AWS, Neon) require SSL
                if (!host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
                    !host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase))
                {
                    builder.SslMode = SslMode.Require;
                }

                return builder.ConnectionString;
            }
            catch
            {
                return rawConnStr;
            }
        }

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(trimmed);
            if (!string.IsNullOrWhiteSpace(builder.Host) &&
                !builder.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
                !builder.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase))
            {
                if (builder.SslMode == SslMode.Disable || builder.SslMode == SslMode.Prefer)
                {
                    builder.SslMode = SslMode.Require;
                }
            }
            return builder.ConnectionString;
        }
        catch
        {
            return rawConnStr;
        }
    }
}

/// <summary>
/// Creates and opens PostgreSQL connections using the configured connection string.
/// Inject IDbConnectionFactory anywhere you need a connection.
/// </summary>
public interface IDbConnectionFactory
{
    IDbConnection Create();
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration config)
    {
        var raw = config["DATABASE_URL"]
            ?? config.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' or 'DATABASE_URL' not found.");

        _connectionString = PostgresConnectionHelper.NormalizeConnectionString(raw);
    }

    public IDbConnection Create()
    {
        var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        return conn;
    }
}
