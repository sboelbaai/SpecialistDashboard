# Server
...existing code...

This folder contains the ASP.NET Core Web API used by the DZH deployment.

## Prerequisites
- .NET SDK 7.0+ (adjust to your project target)
- (Optional) dotnet-ef if you run EF Core migrations locally:
  dotnet tool install --global dotnet-ef

## Quick: run locally (development)
Open PowerShell/CMD in this folder:

Restore, build and run:
```powershell
dotnet restore
dotnet build
dotnet run
```

By default Kestrel listens on the URLs declared in launchSettings or the ASPNETCORE_URLS env var. To force a URL for testing:
```powershell
$env:ASPNETCORE_ENVIRONMENT="Development"
$env:ASPNETCORE_URLS="http://localhost:5000"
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

Example .env (repo root or docker-compose):
```
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=Server=db;Database=dzH;User Id=sa;Password=YourStrong!Passw0rd;
ASPNETCORE_URLS=http://+:5000
```

## Database / EF Core
Apply migrations locally:
```powershell
dotnet ef database update --project . --startup-project .
```
If running via Docker Compose, ensure the database service is up and reachable; consider running migrations as a startup task or separate job.

## Docker / Docker Compose
From the repository root (c:\Users\Ferro\Desktop\DZH-Deployment) the project is included in the compose file. To build and run just the server container:
```cmd
docker compose up --build -d server
```
Replace `server` with the actual service name defined in docker-compose.yml if different.

## Health, logging and endpoints
- Health check endpoint: /health (if implemented)
- Metrics / readiness endpoints depend on project configuration
- Check logs:
```powershell
docker compose logs -f server
# or for local run:
dotnet run
```

## Common issues
- Port in use: change ASPNETCORE_URLS or stop the conflicting service.
- DB connection refused: verify ConnectionStrings and network between containers.
- EF migrations fail: ensure migrations are applied and DB user has permissions.

## Next steps
- Add service-specific env examples and secrets handling (e.g., use Docker secrets or a vault) if you want them included here.