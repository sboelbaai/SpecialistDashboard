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
    Console.WriteLine("--- Using SQLite In-Memory Database for Testing ---");

    DbConnection connection = new SqliteConnection("Filename=:memory:");
    connection.Open();

    builder.Services.AddSingleton(connection);
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(connection));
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
// APPLY DATABASE INITIALIZATION
// ----------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (app.Environment.IsEnvironment("Test"))
    {
        try 
        {
            Console.WriteLine("Initializing In-Memory Database...");
            db.Database.EnsureCreated();
            Console.WriteLine("In-Memory Database created successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating In-Memory DB: {ex.Message}");
            throw; // Fail fast if testing DB can't start
        }
    }
    else
    {
        int maxAttempts = 10;
        TimeSpan delay = TimeSpan.FromSeconds(5);

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                Console.WriteLine($"Trying database migration... Attempt {attempt}/{maxAttempts}");
                db.Database.Migrate();
                Console.WriteLine("Database migration successful!");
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
    var connection = app.Services.GetService<DbConnection>();
    connection?.Dispose();
});

app.Run();