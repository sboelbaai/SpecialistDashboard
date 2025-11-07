using Microsoft.EntityFrameworkCore;
using backend.Data;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add controllers
builder.Services.AddControllers();

// Add EF Core + SQL Server
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AppDb")));

// ✅ Add CORS (allow Vue)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVueClient", policy =>
        policy.WithOrigins(
    "http://localhost:5173",
    "http://localhost"
)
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

// Auto apply migrations on startup (recommended)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// ✅ Enable CORS here
app.UseCors("AllowVueClient");

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// OpenAPI JSON: /openapi/v1.json
app.MapOpenApi();

// Swagger UI: /swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(ui =>
    {
        ui.SwaggerEndpoint("/swagger/v1/swagger.json", "DZH API v1");
        ui.DocumentTitle = "DZH API";
    });
}

app.Run();
