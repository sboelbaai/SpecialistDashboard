using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class NotificationSeeder
    {
        public static void Seed(AppDbContext context)
        {
            if (context.Notifications.Any())
            {
                Console.WriteLine("Notifications already seeded.");
                return;
            }

            var notifications = new List<Notification>
            {
                new Notification
                {
                    Title = "Nieuwe afspraak",
                    Message = "Er is een nieuwe afspraak gepland voor 15 januari 2026 om 10:00.",
                    Type = "appointment",
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                    UserId = 4
                },
                new Notification
                {
                    Title = "Afspraak geannuleerd",
                    Message = "De afspraak van 10 januari 2026 is geannuleerd door de patiënt.",
                    Type = "alert",
                    CreatedAt = DateTime.UtcNow.AddDays(-5),
                    ReadAt = DateTime.UtcNow.AddDays(-4),
                    UserId = 4
                },
                new Notification
                {
                    Title = "Nieuwe verwijzing ontvangen",
                    Message = "U heeft een nieuwe verwijzing ontvangen van Dr. Alice Smith.",
                    Type = "referral",
                    CreatedAt = DateTime.UtcNow.AddHours(-3),
                    UserId = 4
                },
                new Notification
                {
                    Title = "Behandelplan bijgewerkt",
                    Message = "Het behandelplan voor patiënt Bob Johnson is bijgewerkt.",
                    Type = "info",
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    ReadAt = DateTime.UtcNow.AddHours(-12),
                    UserId = 4
                },
                new Notification
                {
                    Title = "Urgente verwijzing",
                    Message = "Urgente verwijzing ontvangen. Actie vereist binnen 24 uur.",
                    Type = "urgent",
                    CreatedAt = DateTime.UtcNow.AddMinutes(-30),
                    UserId = 4
                }
            };

            context.Notifications.AddRange(notifications);
            context.SaveChanges();
            Console.WriteLine($"✅ Seeded {notifications.Count} notifications.");
        }
    }
}