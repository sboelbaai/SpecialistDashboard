using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class GeneralPractitionerSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.GeneralPractitioners.Any()) return;

            var gpUsers = db.Users.Where(u => u.Role == "GeneralPractitioner").ToList();

            foreach (var user in gpUsers)
            {
                db.GeneralPractitioners.Add(new GeneralPractitioner
                {
                    UserId = user.UserId
                });
            }

            db.SaveChanges();
        }
    }
}
