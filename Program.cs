using Microsoft.EntityFrameworkCore;
using backend.Data;
using Microsoft.OpenApi.Models;
using Microsoft.Data.Sqlite; 
using System.Data.Common; 


// The following usings are sufficient for the JSON configuration logic:
using System.Text.Json.Serialization.Metadata; 

var builder = WebApplication.CreateBuilder(args);

// Add controllers
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.TypeInfoResolver = JsonTypeInfoResolver.Combine(
            new DefaultJsonTypeInfoResolver());
    });

// ----------------------------------------------------
// CONDITIONAL DATABASE SETUP
// ----------------------------------------------------
if (builder.Environment.IsEnvironment("Test"))
{
    Console.WriteLine("--- Using SQLite In-Memory Database for Testing ---");
    
    DbConnection connection = new SqliteConnection("Filename=:memory:");
    connection.Open();

    builder.Services.AddSingleton<DbConnection>(connection);
    
    // Use the open connection for the DbContext
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(connection));
}
else
{
    // Use SQL Server for Development and Production environments
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("AppDb")));
}
// ----------------------------------------------------

// Read origins from appsettings.json
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() 
                         ?? Array.Empty<string>();

// Add CORS policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVueClient", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Built-in OpenAPI document
builder.Services.AddOpenApi();

// Add Swagger UI support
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

// Auto apply migrations on startup (This now runs on the SQLite DB in Test env)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // If SQLite is used, it applies migrations to the in-memory database
    db.Database.Migrate();
}

// Enable CORS
app.UseCors("AllowVueClient");

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// OpenAPI and Swagger
app.MapOpenApi();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(ui =>
    {
        ui.SwaggerEndpoint("/swagger/v1/swagger.json", "DZH API v1");
        ui.DocumentTitle = "DZH API";
    });
}

// Ensure the connection is disposed when the application shuts down
app.Lifetime.ApplicationStopped.Register(() =>
{
    var connection = app.Services.GetService<DbConnection>();
    connection?.Dispose();
});

app.Run();