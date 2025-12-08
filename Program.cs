using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.Sqlite; // New namespace for SqliteConnection
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Server.Data;
using Server.Extensions;
using Server.Services;
using System.Data.Common; // New namespace for DbConnection
using System.Text; // Needed for configuring MvcOptions
using System.Text.Json.Serialization.Metadata; 

var builder = WebApplication.CreateBuilder(args);

// Add controllers
// FIX: Enforce application/json Content-Type for all responses by cleaning up formatters
builder.Services.AddControllers(options =>
{
    // Ensure that Schemathesis gets the correct MIME type (application/json)
    // by removing the problematic text/json formatter if it exists.
    var textJsonOutputFormatter = options.OutputFormatters
        .OfType<Microsoft.AspNetCore.Mvc.Formatters.SystemTextJsonOutputFormatter>()
        .FirstOrDefault();

    if (textJsonOutputFormatter != null)
    {
        textJsonOutputFormatter.SupportedMediaTypes.Clear();
        textJsonOutputFormatter.SupportedMediaTypes.Add("application/json");
        textJsonOutputFormatter.SupportedMediaTypes.Add("application/problem+json");
    }
})
.AddJsonOptions(options =>
{
    // This maintains the standard System.Text.Json options configuration
    options.JsonSerializerOptions.TypeInfoResolver = JsonTypeInfoResolver.Combine(
        new DefaultJsonTypeInfoResolver());
});

// ----------------------------------------------------
// CONDITIONAL DATABASE SETUP
// ----------------------------------------------------
if (builder.Environment.IsEnvironment("Test"))
{
    Console.WriteLine("--- Using SQLite In-Memory Database for Testing ---");
    
    // Create and open an in-memory SQLite connection.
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
// END DATABASE SETUP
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

// JWT authentication setup
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection.GetValue<string>("Key") ?? throw new InvalidOperationException("Jwt:Key is missing");
var issuer = jwtSection.GetValue<string>("Issuer");
var audience = jwtSection.GetValue<string>("Audience");

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = signingKey,
        ValidateLifetime = true,
    };
});

// Register application services
builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton<PasswordService>();

// Built-in OpenAPI document
builder.Services.AddOpenApi();

// Add Swagger UI support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGenWithAuth();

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

// Authentication & Authorization middlewares
app.UseAuthentication();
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
// This is necessary to properly clean up the in-memory SQLite database
app.Lifetime.ApplicationStopped.Register(() =>
{
    var connection = app.Services.GetService<DbConnection>();
    connection?.Dispose();
});

app.Run();