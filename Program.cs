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
    Console.WriteLine("--- Using SQLite File Database for Testing ---");
    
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
    .Get<string[]>() ?? new [] { "http://localhost:5173", "http://localhost:4173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVueClient", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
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

// ====================================================
// NIEUW: DATABASE MIGRATIE & SEED LOGICA VOOR TEST 
// ====================================================
if (app.Environment.IsEnvironment("Test"))
{
    Console.WriteLine("--- Applying Migrations and Seeding Test Data (Test Environment) ---");
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        try
        {
            // 1. VOER DE MIGRATIES UIT op de geconfigureerde SQLite file
            // Dit creëert de database en het schema (tabellen, etc.)
            db.Database.Migrate(); 
            
            // 2. VOEG TEST DATA TOE (Seeding)
            // Dit is tijdelijk overgeslagen. Voeg hier later 'SeedTestData.Initialize(db);' toe.
            
            Console.WriteLine("Test database initialization complete (Seeding skipped).");
        }
        catch (Exception ex)
        {
            // Vang de migratiefout op en log deze, maar laat de applicatie opstarten 
            // zodat we de foutmelding in de pipeline log kunnen zien.
            Console.WriteLine($"Error during test database initialization: {ex.Message}");
        }
    }
}
else
{
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<Program>>();
        var db = services.GetRequiredService<AppDbContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();

        var seedFlag = Environment.GetEnvironmentVariable("SEED_GP_DEMO");
        var argsFlag = args?.Contains("--seed-gp-demo") ?? false;

        if (env.IsDevelopment() || seedFlag == "true" || argsFlag)
        {
            await GeneralPractitionerDemoSeeder.SeedAsync(db, logger);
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
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Test")) 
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
            try 
            {
                File.Delete(sqlitePath); 
                Console.WriteLine("Test database file cleaned up.");
            }
            catch { /* Ignore cleanup errors */ }
        }
    }
});

app.Run();