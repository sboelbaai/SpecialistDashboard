using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Microsoft.Data.Sqlite;
using Server.Data;
using Server.Services;
using Server.Seeders;
using System.Data.Common;
using System.Text;

// Add the Newtonsoft.Json using statement
using Newtonsoft.Json;

var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------
// CONTROLLERS + JSON
// ----------------------------------------------------
builder.Services.AddControllers(options =>
{
    // The output formatter clearing logic is kept
    var textJsonOutputFormatter = options.OutputFormatters
        .OfType<Microsoft.AspNetCore.Mvc.Formatters.SystemTextJsonOutputFormatter>()
        .FirstOrDefault();

    if (textJsonOutputFormatter != null)
    {
        // Clear the default System.Text.Json output formatter media types
        textJsonOutputFormatter.SupportedMediaTypes.Clear();
        textJsonOutputFormatter.SupportedMediaTypes.Add("application/json");
        textJsonOutputFormatter.SupportedMediaTypes.Add("application/problem+json");
    }
})

.AddNewtonsoftJson(options =>
{
    // this setting enforces strict schema validation for the request body (additionalProperties: false),
    options.SerializerSettings.MissingMemberHandling = MissingMemberHandling.Error;

    // this line to prevent circular reference errors (the 500 error)**
    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;

});


// ----------------------------------------------------
// DATABASE SETUP
// ----------------------------------------------------
if (builder.Environment.IsEnvironment("Test"))
{
    Console.WriteLine("--- Using SQLite File Database for Testing ---");

    // Read connection string from appsettings.Test.json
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
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 10,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            }));
}

// ----------------------------------------------------
// CORS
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
// JWT
// ----------------------------------------------------
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection.GetValue<string>("Key")
    ?? throw new InvalidOperationException("Jwt:Key missing");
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
        ValidateLifetime = true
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
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DZH API",
        Version = "v1"
    });

    // XML documentation
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);

    // Enable Swagger annotations (process [SwaggerSchema], [SwaggerOperation], etc.)
    c.EnableAnnotations();


    // JWT security scheme
    var jwtSecurityScheme = new OpenApiSecurityScheme
    {
        Scheme = "bearer",
        BearerFormat = "JWT",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Description = "Enter 'Bearer {token}'",
        Reference = new OpenApiReference
        {
            Id = JwtBearerDefaults.AuthenticationScheme,
            Type = ReferenceType.SecurityScheme
        }
    };

    // Add "Bearer" definition
    c.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, jwtSecurityScheme);
});


var app = builder.Build();

// ----------------------------------------------------
// SEEDER-ONLY MODE
// ----------------------------------------------------
bool runSeeder = args.Contains("--seed");

if (runSeeder)
{
    Console.WriteLine("--- Running in SEEDER-ONLY mode ---");

    using (var scope = app.Services.CreateScope())
    {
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
    }

    Environment.Exit(0);
}

// // ----------------------------------------------------
// // TEST ENV MIGRATION + SEEDING
// // ----------------------------------------------------
// if (app.Environment.IsEnvironment("Test"))
// {
//     Console.WriteLine("--- Applying Migrations and Seeding Test DB ---");

//     using (var scope = app.Services.CreateScope())
//     {
//         try
//         {
//             var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
//             var passwordService = scope.ServiceProvider.GetRequiredService<PasswordService>();

//             db.Database.Migrate();
//             DatabaseSeeder.SeedAll(db, passwordService);

//             Console.WriteLine("Test DB ready.");
//         }
//         catch (Exception ex)
//         {
//             Console.WriteLine($"Test DB error: {ex.Message}");
//         }
//     }
// }
// else
// {
//     using (var scope = app.Services.CreateScope())
//     {
//         var services = scope.ServiceProvider;
//         var logger = services.GetRequiredService<ILogger<Program>>();
//         var db = services.GetRequiredService<AppDbContext>();
//         var env = services.GetRequiredService<IWebHostEnvironment>();

//         var seedFlag = Environment.GetEnvironmentVariable("SEED_GP_DEMO");
//         var argsFlag = args?.Contains("--seed-gp-demo") ?? false;

//         // if (env.IsDevelopment() || seedFlag == "true" || argsFlag)
//         // {
//         //     await GeneralPractitionerDemoSeeder.SeedAsync(db, logger);
//         // }
//     }
// }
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

app.Run();