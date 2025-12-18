using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class SpecialistSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.Specialists.Any()) return;

            var specialistUsers = db.Users.Where(u => u.Role == "Specialist").ToList();

            foreach (var user in specialistUsers)
            {
                db.Specialists.Add(new Specialist
                {
                    UserId = user.UserId,
                    Specialty = "Cardiology"
                });
            }

            db.SaveChanges();
        }
    }
}
