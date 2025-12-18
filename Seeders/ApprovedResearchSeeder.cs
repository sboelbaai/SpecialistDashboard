using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class ApprovedResearchSeeder
    {
        public static void Seed(AppDbContext db)
        {
            // Skip if permissions already exist
            if (db.AppointmentResultPermissions.Any(arp => arp.PermissionGivenAt != null)) return;

            // Use existing completed appointments with results
            var sourceAppointments = db.Appointments
                .Where(a => a.Status == "Completed" && a.Results != null)
                .OrderByDescending(a => a.ScheduledAt)
                .Take(5)
                .ToList();

            if (sourceAppointments.Count == 0)
            {
                return; // nothing to seed
            }

            var now = DateTime.UtcNow;
            for (int i = 0; i < sourceAppointments.Count; i++)
            {
                var appt = sourceAppointments[i];
                db.AppointmentResultPermissions.Add(new AppointmentResultPermission
                {
                    AppointmentId = appt.AppointmentId,
                    PermissionGivenAt = now.AddDays(-(i + 1)),
                    SenderId = appt.SpecialistId,
                    ReceiverId = appt.SpecialistId // reuse specialist as sender/receiver for demo data
                });
            }

            db.SaveChanges();
        }
    }
}