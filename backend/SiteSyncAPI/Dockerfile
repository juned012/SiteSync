# ── Multi-stage Dockerfile for SiteSync.API on Render ─────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file and restore dependencies
COPY ["backend/SiteSyncAPI/SiteSync.API.csproj", "backend/SiteSyncAPI/"]
RUN dotnet restore "backend/SiteSyncAPI/SiteSync.API.csproj"

# Copy full backend source and publish
COPY backend/SiteSyncAPI/ backend/SiteSyncAPI/
WORKDIR "/src/backend/SiteSyncAPI"
RUN dotnet publish "SiteSync.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ── Runtime Stage ─────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Expose standard ASP.NET / Render port and prevent inotify exhaustion
ENV ASPNETCORE_HTTP_PORTS=8080
ENV DOTNET_USE_POLLING_FILE_WATCHER=1
ENV DOTNET_EnableDiagnostics=0
EXPOSE 8080

ENTRYPOINT ["dotnet", "SiteSync.API.dll"]
