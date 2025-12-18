using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class CompletedResearchSeeder
    {
        public static void Seed(AppDbContext db)
        {
            // If completed appointments with results already exist, skip seeding
            if (db.Appointments.Any(a => a.Status == "Completed" && a.Results != null)) return;

            var gp = db.GeneralPractitioners
                .FirstOrDefault();
            var patients = db.Patients
                .Where(p => gp != null && p.GeneralPractitionerId == gp.GeneralPractitionerId)
                .ToList();

            var specialist = db.Specialists.FirstOrDefault();
            var treatment = db.Treatments.FirstOrDefault();
            var insurance = db.InsuranceCompanies.FirstOrDefault();

            if (gp == null || specialist == null || treatment == null || insurance == null || patients.Count == 0)
            {
                return; // prerequisites not met
            }

            var now = DateTime.UtcNow;
            for (int i = 0; i < Math.Min(5, patients.Count); i++)
            
            {
                var patient = patients[i];

                db.Appointments.Add(new Appointment
                {
                    Status = "Completed",
                    ScheduledAt = now.AddDays(-(i + 1)),
                    Results = $"Onderzoeksresultaat #{i + 1} voor patiënt {patient.PatientId}",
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