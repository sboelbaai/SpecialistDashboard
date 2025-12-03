using Microsoft.EntityFrameworkCore;
using Server.Data;
using Microsoft.OpenApi.Models;
using Microsoft.Data.Sqlite;
using System.Data.Common;
using System.Text.Json.Serialization.Metadata;

var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------
// CONTROLLERS + JSON
// ----------------------------------------------------
builder.Services.AddControllers(options =>
{
    var textJsonOutputFormatter = options.OutputFormatters
        .OfType<Microsoft.AspNetCore.Mvc.Formatters.SystemTextJsonOutputFormatter>()
        .FirstOrDefault();

    if (textJsonOutputFormatter != null)
    {
        textJsonOutputFormatter.SupportedMediaTypes.Clear();
        textJsonOutputFormatter.SupportedMediaTypes.Add("application/json");
    }
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.TypeInfoResolver =
        JsonTypeInfoResolver.Combine(new DefaultJsonTypeInfoResolver());
});

// ----------------------------------------------------
// DATABASE SETUP
// ----------------------------------------------------
if (builder.Environment.IsEnvironment("Test"))
{
    Console.WriteLine("--- Using SQLite Test Database ---");
    var sqlitePath = Path.Combine(Directory.GetCurrentDirectory(), "test.db");
    var connectionString = $"Data Source={sqlitePath}";
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(connectionString));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("AppDb"),
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 10,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            }));
}

// ----------------------------------------------------
// CORS SETUP
// ----------------------------------------------------
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVueClient", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// ----------------------------------------------------
// SWAGGER
// ----------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DZH API",
        Version = "v1"
    });
});

var app = builder.Build();

// ----------------------------------------------------
// APPLY DATABASE MIGRATIONS
// ----------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    int maxAttempts = 10;
    TimeSpan delay = TimeSpan.FromSeconds(5);

    for (int attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            if (app.Environment.IsEnvironment("Test"))
            {
                Console.WriteLine("TEST MODE: Applying migrations on SQLite test DB...");
            }
            else
            {
                Console.WriteLine("DEV/PROD MODE: Applying migrations on SQL Server...");
            }

            db.Database.Migrate();
            Console.WriteLine("Database migrations applied successfully!");
            break;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Database not ready: {ex.Message}");

            if (attempt == maxAttempts)
            {
                Console.WriteLine("Max retry attempts reached. Exiting...");
                throw;
            }

            await Task.Delay(delay);
        }
    }
}

// ----------------------------------------------------
// PIPELINE
// ----------------------------------------------------
app.UseCors("AllowVueClient");

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

// ----------------------------------------------------
// DEVELOPMENT SWAGGER
// ----------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(ui =>
    {
        ui.SwaggerEndpoint("/swagger/v1/swagger.json", "DZH API v1");
        ui.DocumentTitle = "DZH API";
    });
}

// ----------------------------------------------------
// CLEAN UP SQLITE ON SHUTDOWN
// ----------------------------------------------------
app.Lifetime.ApplicationStopped.Register(() =>
{
    if (app.Environment.IsEnvironment("Test"))
    {
        var sqlitePath = Path.Combine(Directory.GetCurrentDirectory(), "test.db");
        if (File.Exists(sqlitePath))
        {
            File.Delete(sqlitePath);
            Console.WriteLine($"Deleted SQLite test DB: {sqlitePath}");
        }
    }
});

app.Run();
