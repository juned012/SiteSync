using DotNetEnv;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Data;
using SiteSync.API.Middleware;
using SiteSync.API.Repositories.Interfaces;
using SiteSync.API.Repositories.Implementations;
using SiteSync.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.IdentityModel.Tokens;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Serialization;

var envCandidates = new[]
{
    Path.Combine(Directory.GetCurrentDirectory(), "backend", ".env"),
    Path.Combine(Directory.GetCurrentDirectory(), ".env"),
    Path.Combine(AppContext.BaseDirectory, ".env"),
    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".env"),
    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "backend", ".env")
};
bool envLoaded = false;
foreach (var candidate in envCandidates)
{
    if (File.Exists(candidate))
    {
        Env.Load(candidate);
        envLoaded = true;
        break;
    }
}
if (!envLoaded)
{
    Env.Load();
}

var builder = WebApplication.CreateBuilder(args);

// Configure dynamic port and URL binding:
var portEnv = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portEnv))
{
    builder.WebHost.UseUrls($"http://*:{portEnv}");
}
else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")) &&
         builder.Configuration["Urls"] == null)
{
    builder.WebHost.UseUrls("http://localhost:8080;http://127.0.0.1:8080");
}

// ══════════════════════════════════════════════════════════════
//  CORS (Development & Local Origins)
// ══════════════════════════════════════════════════════════════
var defaultOrigins = new[]
{
    "https://site-sync-sage.vercel.app",
    "http://localhost:4200",
    "http://127.0.0.1:4200",
    "http://localhost:3000",
    "http://localhost:5173",
    "http://127.0.0.1:5173",
    "http://localhost:8080",
    "http://127.0.0.1:8080",
    "https://localhost:8080",
    "https://localhost:63234",
    "http://localhost:63235"
};

var configOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
var envOrigins = (Environment.GetEnvironmentVariable("ALLOWED_ORIGINS") ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

var allowedOrigins = defaultOrigins
    .Concat(configOrigins)
    .Concat(envOrigins)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
            {
                if (string.IsNullOrWhiteSpace(origin)) return false;
                try
                {
                    var uri = new Uri(origin);
                    var host = uri.Host.ToLowerInvariant();
                    return host == "localhost" ||
                           host == "127.0.0.1" ||
                           host.EndsWith("vercel.app") ||
                           allowedOrigins.Any(ao => ao.TrimEnd('/').Equals(origin.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));
                }
                catch
                {
                    return false;
                }
            })
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// ══════════════════════════════════════════════════════════════
//  JSON + Controllers
// ══════════════════════════════════════════════════════════════
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        opts.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        opts.JsonSerializerOptions.Converters.Add(new SiteSync.API.Common.JsonConverters.UtcDateTimeConverter());
        opts.JsonSerializerOptions.Converters.Add(new SiteSync.API.Common.JsonConverters.NullableUtcDateTimeConverter());
    });

// ══════════════════════════════════════════════════════════════
//  Response Compression (Brotli + Gzip)
// ══════════════════════════════════════════════════════════════
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
    {
        "application/json",
        "application/javascript",
        "text/css",
        "text/plain"
    });
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Fastest;
});

builder.Services.Configure<GzipCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Fastest;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SiteSync API", Version = "v1",
        Description = "Construction & Civil Contract Management SaaS Platform API" });

    // JWT auth in Swagger
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter your JWT token"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ══════════════════════════════════════════════════════════════
//  JWT Authentication
// ══════════════════════════════════════════════════════════════
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? Environment.GetEnvironmentVariable("Jwt__Key")
    ?? "SiteSyncSuperSecretKey2026!@#$%^&*";

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SiteSyncAPI";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "SiteSyncApp";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// ── Authorization Policies ──────────────────────────────────
builder.Services.AddAuthorization(Policies.ConfigurePolicies);

// ══════════════════════════════════════════════════════════════
//  Dependency Injection
// ══════════════════════════════════════════════════════════════
builder.Services.AddHttpContextAccessor();

// In-Memory Caching Engine (Centralized Platform Cache)
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SiteSync.API.Common.Caching.ICacheService, SiteSync.API.Common.Caching.MemoryCacheService>();

// DNS Lookup Client (MX / Deliverability Validation)
builder.Services.AddSingleton<DnsClient.ILookupClient>(sp =>
{
    var options = new DnsClient.LookupClientOptions
    {
        Timeout = TimeSpan.FromSeconds(3),
        Retries = 1,
        UseCache = true
    };
    return new DnsClient.LookupClient(options);
});

// Centralized Email Validation Service
builder.Services.AddScoped<SiteSync.API.Common.Validation.IEmailValidationService, SiteSync.API.Common.Validation.EmailValidationService>();

// Data Connection Factory
builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

// Core Auth & Identity
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();

// Data Repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IOrganizationRepository, OrganizationRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<IExpenseRepository, ExpenseRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IMaterialRepository, MaterialRepository>();
builder.Services.AddScoped<IMaterialRequestRepository, MaterialRequestRepository>();
builder.Services.AddScoped<IDailyReportRepository, DailyReportRepository>();
builder.Services.AddScoped<ISiteIssueRepository, SiteIssueRepository>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();

// Business Logic Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IOrganizationService, OrganizationService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IMaterialService, MaterialService>();
builder.Services.AddScoped<IDailyReportService, DailyReportService>();
builder.Services.AddScoped<ISiteIssueService, SiteIssueService>();
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();
builder.Services.AddScoped<IFileCompressorService, FileCompressorService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// Razorpay Subscription Gateway
builder.Services.Configure<SiteSync.API.Services.Razorpay.RazorpayOptions>(options =>
{
    builder.Configuration.GetSection(SiteSync.API.Services.Razorpay.RazorpayOptions.SectionName).Bind(options);

    var envKeyId = Environment.GetEnvironmentVariable("RAZORPAY_KEY_ID");
    if (!string.IsNullOrWhiteSpace(envKeyId)) options.KeyId = envKeyId;

    var envKeySecret = Environment.GetEnvironmentVariable("RAZORPAY_KEY_SECRET");
    if (!string.IsNullOrWhiteSpace(envKeySecret)) options.KeySecret = envKeySecret;

    var envWebhookSecret = Environment.GetEnvironmentVariable("RAZORPAY_WEBHOOK_SECRET");
    if (!string.IsNullOrWhiteSpace(envWebhookSecret)) options.WebhookSecret = envWebhookSecret;

    var envMode = Environment.GetEnvironmentVariable("RAZORPAY_MODE");
    if (!string.IsNullOrWhiteSpace(envMode)) options.Mode = envMode;
});
builder.Services.AddHttpClient<SiteSync.API.Services.Razorpay.IRazorpayService, SiteSync.API.Services.Razorpay.RazorpayService>();

// Subscription Enforcement (centralized quota checking for all resource operations)
builder.Services.AddScoped<ISubscriptionEnforcementService, SubscriptionEnforcementService>();

// Background Services
builder.Services.AddHostedService<SubscriptionExpirationService>();

// ══════════════════════════════════════════════════════════════
//  BUILD APP
// ══════════════════════════════════════════════════════════════
var app = builder.Build();

// ── Middleware Pipeline ─────────────────────────────────────
app.UseResponseCompression();
app.UseMiddleware<ExceptionMiddleware>();

app.UseRouting();
app.UseCors("AllowFrontend");

// ── Security Headers Middleware ─────────────────────────────
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    if (context.Request.Path.StartsWithSegments("/api/documents"))
    {
        // Allow the frontend applications (Vercel production & localhost) to embed PDF/document previews in iframes
        context.Response.Headers.Append("Content-Security-Policy", "frame-ancestors 'self' https://site-sync-sage.vercel.app http://localhost:4200 http://localhost:8080 http://127.0.0.1:4200 http://127.0.0.1:8080");
    }
    else
    {
        context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");
    }
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    await next();
});

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("EnableSwagger", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "SiteSync API v1"));
}
else
{
    app.UseHsts();
}

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var name = ctx.File.Name.ToLowerInvariant();
        if (name.EndsWith(".js") || name.EndsWith(".css") || name.EndsWith(".html") || name.EndsWith(".json"))
        {
            if (ctx.Context.Response.ContentType != null && !ctx.Context.Response.ContentType.Contains("charset", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Context.Response.ContentType += "; charset=utf-8";
            }
        }
    }
});
app.UseAuthentication();
app.UseAuthorization();

// ── Health Check Endpoints (For Render / Monitoring) ────────
app.MapGet("/health", (IDbConnectionFactory dbFactory) =>
{
    try
    {
        using var conn = dbFactory.Create();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT 1";
        cmd.ExecuteScalar();
        return Results.Ok(new { status = "healthy", database = "connected", timestamp = DateTime.UtcNow, service = "SiteSync API" });
    }
    catch (Exception ex)
    {
        return Results.Json(new { status = "unhealthy", database = "failed", error = ex.Message, timestamp = DateTime.UtcNow }, statusCode: 503);
    }
});

app.MapGet("/api/health", (IDbConnectionFactory dbFactory) =>
{
    try
    {
        using var conn = dbFactory.Create();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT 1";
        cmd.ExecuteScalar();
        return Results.Ok(new { status = "healthy", database = "connected", timestamp = DateTime.UtcNow, service = "SiteSync API" });
    }
    catch (Exception ex)
    {
        return Results.Json(new { status = "unhealthy", database = "failed", error = ex.Message, timestamp = DateTime.UtcNow }, statusCode: 503);
    }
});

app.MapControllers();

// ── PostgreSQL Database Initialization & Seeding ────────────
try
{
    DatabaseInitializer.Initialize(app.Configuration, app.Environment);
}
catch (Exception ex)
{
    Console.WriteLine($"[DatabaseInitializer Warning]: {ex.Message}");
}

app.Run();
