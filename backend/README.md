# SiteSync Backend API

A high-performance ASP.NET Core Web API with Dapper and PostgreSQL for the SiteSync construction and civil contract management SaaS platform.

---

## 📁 Clean Folder Structure

```
backend/
├── Auth/                      # Authentication logic (JWT handlers, token generation)
├── Authorization/             # Permission & role-based policies
├── Common/                    # Global constants, exceptions, response envelopes, helpers
├── Controllers/               # REST API endpoints (Auth, Projects, Tasks, Users, etc.)
├── Data/                      # Database connection factory & schema initializers
│   ├── 001_Postgres_Schema.sql# Auto-executing PostgreSQL database schema
│   └── Scripts/               # Additional SQL migration & seed scripts
├── DTOs/                      # Request & response data shapes
├── Mappers/                   # Data transfer object mappings
├── Middleware/                # Global exception handling & security middleware
├── Models/                    # Core domain entities
├── Properties/
│   └── launchSettings.json    # Local development server ports & profiles
├── Repositories/              # High-performance Dapper repository layer
│   ├── Implementations/       # SQL queries and repository implementations
│   └── Interfaces/            # Repository contracts
├── Services/                  # Business logic services
├── wwwroot/                   # Static web assets
├── appsettings.json           # Application configuration & connection strings
├── appsettings.Example.json   # Configuration template
├── Program.cs                 # Application bootstrap, DI, CORS & middleware pipeline
├── SiteSync.API.csproj        # .NET project configuration
└── SiteSync.API.sln           # Visual Studio solution file
```

---

## 🚀 Running Locally

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL database (Local or Cloud like Supabase, Neon, Render)

### Run the API
```bash
cd backend
dotnet restore
dotnet run
```

* **Local URLs**:
  * Unified Port: `http://localhost:8080` (Docker & local)
  * Alternative Ports: `https://localhost:63234`, `http://localhost:63235`
* **Swagger API Docs**: `http://localhost:8080/swagger`
* **Health Check**: `http://localhost:8080/api/health`

---

## 🔑 Default Credentials (SuperAdmin)

When the backend starts up, the database schema and default super administrator are automatically seeded:

* **Username**: `superadmin`
* **Password**: `SuperAdmin@123`
* **Email**: `superadmin@sitesync.com`

---

## 🌐 Deploying Anywhere

Because `SiteSync.API.csproj` and `Program.cs` are placed directly in the `backend/` root directory, deploying to any cloud provider is straightforward:

| Platform | Root Directory | Build Command | Start Command |
| :--- | :--- | :--- | :--- |
| **Render** | `backend` | `dotnet publish -c Release -o ./publish /p:UseAppHost=false` | `dotnet ./publish/SiteSync.API.dll` |
| **Railway** | `backend` | Auto-detected | Auto-detected |
| **Fly.io** | `backend` | Auto-detected | Auto-detected |
| **Azure App Service** | `backend` | Auto-detected | Auto-detected |
| **Docker** | `backend` | Simple 1-stage or multi-stage from `./` | `dotnet SiteSync.API.dll` |
