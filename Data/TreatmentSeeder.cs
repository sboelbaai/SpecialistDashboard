using Microsoft.EntityFrameworkCore;
using Server.Models;

namespace Server.Data
{
    public static class TreatmentSeeder
    {
        public static async Task SeedAsync(AppDbContext db, ILogger logger)
        {
            await db.Database.MigrateAsync();

            if (await db.Treatments.AnyAsync())
            {
                logger.LogInformation("Treatment seed skipped: treatments already exist.");
                return;
            }

            var treatments = new List<Treatment>
            {
                new() { Name = "Echocardiogram", DurationInMinutes = 30, Price = 100m, Description = "Echo onderzoek" },
                new() { Name = "Bloedonderzoek", DurationInMinutes = 15, Price = 45m, Description = "Algemeen lab" },
                new() { Name = "MRI", DurationInMinutes = 60, Price = 550m, Description = "MRI scan" },
                new() { Name = "CT-scan", DurationInMinutes = 45, Price = 420m, Description = "CT scan" },
                new() { Name = "Röntgen", DurationInMinutes = 20, Price = 75m, Description = "Röntgenfoto" },
            };

            await db.Treatments.AddRangeAsync(treatments);
            await db.SaveChangesAsync();

            logger.LogInformation("Treatment seed completed: {Count} treatments added.", treatments.Count);
        }
    }
}
