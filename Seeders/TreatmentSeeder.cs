using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class TreatmentSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.Treatments.Any()) return;

            db.Treatments.AddRange(new List<Treatment>
            {
                new Treatment { Name = "General Checkup", DurationInMinutes = 30, Price = 50 },
                new Treatment { Name = "Cardiac Exam", DurationInMinutes = 60, Price = 120 }
            });

            db.SaveChanges();
        }
    }
}
