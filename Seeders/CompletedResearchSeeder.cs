using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class CompletedResearchSeeder
    {
        public static void Seed(AppDbContext db)
        {
            // Clear old completed research appointments first
            var oldAppointments = db.Appointments
                .Where(a => a.Status == "Completed" && a.Results != null)
                .ToList();
            if (oldAppointments.Any())
            {
                db.Appointments.RemoveRange(oldAppointments);
                db.SaveChanges();
            }

            // Get all GPs to distribute appointments across multiple GPs
            var allGps = db.GeneralPractitioners.ToList();
            if (allGps.Count == 0) return;

            var specialist = db.Specialists.FirstOrDefault();
            var treatment = db.Treatments.FirstOrDefault();

            if (specialist == null || treatment == null)
            {
                return; // prerequisites not met
            }

            var now = DateTime.UtcNow;
            int appointmentCount = 0;

            // Create appointments for patients of each GP
            foreach (var gp in allGps)
            {
                var patients = db.Patients
                    .Where(p => p.GeneralPractitionerId == gp.GeneralPractitionerId)
                    .ToList();

                // Create up to 8 appointments spread across GPs
                int patientsToUse = Math.Min(8 - appointmentCount, patients.Count);

                for (int i = 0; i < patientsToUse && appointmentCount < 8; i++)
                {
                    var patient = patients[i];

                    db.Appointments.Add(new Appointment
                    {
                        Status = "Completed",
                        ScheduledAt = now.AddDays(-(appointmentCount + 1)),
                        Results = $"Onderzoeksresultaat #{appointmentCount + 1} voor patiënt {patient.PatientId}. " +
                                  $"Behandeling uitgevoerd op {now.AddDays(-(appointmentCount + 1)):dd-MM-yyyy}. " +
                                  $"Bevindingen: {(appointmentCount % 2 == 0 ? "Normaal" : "Verdere controle aanbevolen")}.",
                        TreatmentId = treatment.TreatmentId,
                        SpecialistId = specialist.SpecialistId,
                        PatientId = patient.PatientId,
                        InsuranceCompanyId = patient.InsuranceCompanyId,
                        ReferralId = null
                    });

                    appointmentCount++;
                }

                if (appointmentCount >= 8) break;
            }

            // ADDed: also create some upcoming Scheduled appointments for the dashboard
            // Create 6 future appointments at 10:00 on the next days
            var upcomingPatients = db.Patients.Take(6).ToList();
            for (int i = 0; i < upcomingPatients.Count; i++)
            {
                var patient = upcomingPatients[i];
                db.Appointments.Add(new Appointment
                {
                    Status = "Scheduled",
                    Results = null,
                    ScheduledAt = now.Date.AddDays(i + 1).AddHours(10), 
                    TreatmentId = treatment.TreatmentId,
                    SpecialistId = specialist.SpecialistId,
                    PatientId = patient.PatientId,
                    InsuranceCompanyId = patient.InsuranceCompanyId,
                    ReferralId = null
                });
            }

            db.SaveChanges();
        }
    }
}