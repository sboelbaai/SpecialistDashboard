using Server.Data;
using Server.Models;
using Server.Services;

namespace Server.Seeders
{
    public static class UserSeeder
    {
        public static void Seed(AppDbContext db, PasswordService passwordService)
        {
            if (db.Users.Any()) return;

            var users = new List<User>  
            {
                new User { Email = "gp1@example.com", FirstName = "Alice", LastName = "Smith", PasswordHash = passwordService.HashPassword("Gp123!"), Role = "GeneralPractitioner" },
                new User { Email = "gp2@example.com", FirstName = "Allie", LastName = "Smith", PasswordHash = passwordService.HashPassword("Gp2123!"), Role = "GeneralPractitioner" },
                new User { Email = "patient1@example.com", FirstName = "Bob", LastName = "Johnson", PasswordHash = passwordService.HashPassword("Patient123!"), Role = "Patient" },
                new User { Email = "specialist1@example.com", FirstName = "Dr. Carol", LastName = "White", PasswordHash = passwordService.HashPassword("Spec123!"), Role = "Specialist" }
            };

            db.Users.AddRange(users);
            db.SaveChanges();
        }
    }
}
