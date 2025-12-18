using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class ApprovedResearchSeeder
    {
        public static void Seed(AppDbContext db)
        {
            // Clear old permissions first
            var oldPermissions = db.AppointmentResultPermissions
                .Where(arp => arp.PermissionGivenAt != null)
                .ToList();
            if (oldPermissions.Any())
            {
                db.AppointmentResultPermissions.RemoveRange(oldPermissions);
                db.SaveChanges();
            }

            // Use existing completed appointments with results and include Patient to get GP
            // Take only 2-3 appointments so some remain without permission for "Voltooide onderzoeken" tab
            var sourceAppointments = db.Appointments
                .Where(a => a.Status == "Completed" && a.Results != null)
                .OrderByDescending(a => a.ScheduledAt)
                .Take(2) // Only create permissions for 2 appointments, leaving others without permission
                .ToList(); // Materialize first

            Console.WriteLine($"[ApprovedResearchSeeder] Found {sourceAppointments.Count} completed appointments");

            if (sourceAppointments.Count == 0)
            {
                Console.WriteLine("[ApprovedResearchSeeder] No completed appointments found to create permissions for");
                return; // nothing to seed
            }

            var now = DateTime.UtcNow;
            int permissionsCreated = 0;
            
            for (int i = 0; i < sourceAppointments.Count; i++)
            {
                var appt = sourceAppointments[i];
                
                // Get patient to retrieve GeneralPractitionerId
                var patient = db.Patients.FirstOrDefault(p => p.PatientId == appt.PatientId);
                
                if (patient?.GeneralPractitionerId != null)
                {
                    db.AppointmentResultPermissions.Add(new AppointmentResultPermission
                    {
                        AppointmentId = appt.AppointmentId,
                        PermissionGivenAt = now.AddDays(-(i + 1)),
                        ReceiverId = patient.GeneralPractitionerId
                    });
                    permissionsCreated++;
                    Console.WriteLine($"[ApprovedResearchSeeder] Created permission for appointment {appt.AppointmentId}, GP {patient.GeneralPractitionerId}");
                }
            }

            db.SaveChanges();
            Console.WriteLine($"[ApprovedResearchSeeder] Created {permissionsCreated} permissions total");
        }
    }
}