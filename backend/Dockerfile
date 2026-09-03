# ── Multi-stage Dockerfile for SiteSync Backend API ──────────
# Compatible with local Docker desktop and all cloud providers (Render, Railway, Fly.io, AWS, Azure, GCP)

# ── Stage 1: Build & Publish ─────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file and restore NuGet packages (cached unless csproj changes)
COPY ["SiteSync.API.csproj", "./"]
RUN dotnet restore "SiteSync.API.csproj"

# Copy source code and build production release
COPY . .
RUN dotnet publish "SiteSync.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ── Stage 2: Runtime ─────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Copy published application and assets
COPY --from=build /app/publish .

# Expose standard port 8080
ENV ASPNETCORE_HTTP_PORTS=8080
ENV DOTNET_USE_POLLING_FILE_WATCHER=1
ENV DOTNET_EnableDiagnostics=0

EXPOSE 8080

ENTRYPOINT ["dotnet", "SiteSync.API.dll"]
