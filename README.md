# Server
...existing code...

This folder contains the ASP.NET Core Web API used by the DZH deployment.

## Prerequisites
- .NET SDK 9.0+ (adjust to your project target)
- (Optional) dotnet-ef if you run EF Core migrations locally:
  dotnet tool install --global dotnet-ef

## Quick: run locally (development)
Open CMD in this folder:

Restore, build and run:
```cmd
dotnet restore
dotnet build
dotnet run
```

Swagger (if enabled) is usually at:
http://localhost:5000/swagger

## Configuration
The app reads configuration from:
- appsettings.json
- appsettings.{Environment}.json
- environment variables (higher priority)

Common environment variables / appsettings keys:
- ASPNETCORE_ENVIRONMENT=Development|Staging|Production
- ConnectionStrings__DefaultConnection = "Server=...;Database=...;User Id=...;Password=...;"
- Logging__LogLevel__Default = "Information"
- AllowedHosts = "*"


## Docker / Docker Compose

```cmd
docker compose up --build -d 
```

## Health, logging and endpoints
- Health check endpoint: /health (if implemented)
- Metrics / readiness endpoints depend on project configuration
- Check logs:
```powershell
docker compose logs -f server
# or for local run:
dotnet run
```

