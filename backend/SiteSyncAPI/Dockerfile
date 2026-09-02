# ── Multi-stage Dockerfile for SiteSync.API on Render ─────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files and restore dependencies
COPY ["SiteSync.API.csproj", "./"]
RUN dotnet restore "SiteSync.API.csproj"

# Copy source and publish
COPY . .
RUN dotnet publish "SiteSync.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ── Runtime Stage ─────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Expose standard ASP.NET / Render port
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "SiteSync.API.dll"]
