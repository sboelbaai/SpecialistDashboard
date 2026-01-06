using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Server.Data;
using Server.Services;
using Server.Seeders;
using System.Text;
using Newtonsoft.Json;
using System.Security.Claims; 
using System.IdentityModel.Tokens.Jwt; 

var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------
// FIX: PREVENT DEFAULT CLAIM MAPPING
// ----------------------------------------------------
// This ensures that the long claim name coming from your TokenService
// isn't messed up by .NET's default behavior.
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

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
        textJsonOutputFormatter.SupportedMediaTypes.Add("application/problem+json");
    }
})
.AddNewtonsoftJson(options =>
{
    options.SerializerSettings.MissingMemberHandling = MissingMemberHandling.Error;
    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
});

// ----------------------------------------------------
// DATABASE SETUP
// ----------------------------------------------------
if (builder.Environment.IsEnvironment("Test"))
{
    Console.WriteLine("--- Using SQLite File Database for Testing ---");
    var connectionString = builder.Configuration.GetConnectionString("AppDb")
        ?? throw new InvalidOperationException("Connection string 'AppDb' missing in appsettings.Test.json");

    builder.Services.AddDbContext<AppDbContext>(options =>
    {
        options.UseSqlite(connectionString);
        options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
    });
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("AppDb"),
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(10, TimeSpan.FromSeconds(5), null);
            }));
}

// ----------------------------------------------------
// CORS
// ----------------------------------------------------
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVueClient", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// ----------------------------------------------------
// JWT AUTH
// ----------------------------------------------------
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection.GetValue<string>("Key") ?? throw new InvalidOperationException("Jwt:Key missing");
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
        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
        
        // ✅ FIX: Use ClaimTypes.Role to match your TokenService exactly
        // This maps the "http://schemas..." string automatically.
        RoleClaimType = ClaimTypes.Role,
    };
});

// ----------------------------------------------------
// SERVICES
// ----------------------------------------------------
builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton<PasswordService>();

// ----------------------------------------------------
// SWAGGER
// ----------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "DZH API", Version = "v1" });

    // Optional: Load XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) 
    {
        c.IncludeXmlComments(xmlPath);
    }
    c.EnableAnnotations();

    // --- Use OAuth2 Password Flow ---
    c.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Description = "Login with email & password to receive JWT",
        Flows = new OpenApiOAuthFlows
        {
            Password = new OpenApiOAuthFlow
            {
                TokenUrl = new Uri("/api/Auth/SwaggerLogin", UriKind.Relative),
                Scopes = new Dictionary<string, string>() 
            }
        }
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "oauth2"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ----------------------------------------------------
// SEEDER-ONLY MODE
// ----------------------------------------------------
bool runSeeder = Environment.GetCommandLineArgs().Contains("--seed");

if (runSeeder)
{
    Console.WriteLine("--- Running in SEEDER-ONLY mode ---");
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        var passwordService = services.GetRequiredService<PasswordService>();

        db.Database.Migrate();
        DatabaseSeeder.SeedAll(db, passwordService);

        Console.WriteLine("Seeder complete.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Seeder error: {ex.Message}");
        Environment.Exit(1);
    }

    Environment.Exit(0);
}

// ----------------------------------------------------
// TEST ENV SEEDING
// ----------------------------------------------------
if (app.Environment.IsEnvironment("Test"))
{
    Console.WriteLine("--- Seeding Test DB (without migrations) ---");
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        var passwordService = services.GetRequiredService<PasswordService>();

        DatabaseSeeder.SeedAll(db, passwordService); 
        Console.WriteLine("Test DB ready.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Test DB error: {ex.Message}");
    }
}

// ----------------------------------------------------
// MIDDLEWARE PIPELINE
// ----------------------------------------------------
app.UseCors("AllowVueClient");

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ----------------------------------------------------
// SWAGGER UI
// ----------------------------------------------------
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Test"))
{
    app.UseSwagger();
    app.UseSwaggerUI(ui =>
    {
        ui.SwaggerEndpoint("/swagger/v1/swagger.json", "DZH API v1");
        ui.DocumentTitle = "DZH API";

        ui.OAuthClientId("swagger-ui"); 
        ui.OAuthAppName("DZH API - Swagger");
        ui.OAuthUsePkce(); 
    });
}

// ----------------------------------------------------
// SQLITE CLEANUP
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
                Console.WriteLine("Test database cleaned up.");
            }
            catch { }
        }
    }
});

// ----------------------------------------------------
// APPLY MIGRATIONS IN DEV/PROD
// ----------------------------------------------------
if (!app.Environment.IsEnvironment("Test"))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        if (db.Database.GetPendingMigrations().Any())
        {
            Console.WriteLine("--- Applying Migrations ---");
            db.Database.Migrate();
            Console.WriteLine("--- Migrations Applied Successfully ---");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"An error occurred while migrating the database: {ex.Message}");
    }
}

app.Run();