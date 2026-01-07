using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class HealthRecordSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.HealthRecords.Any()) return;

            var gp = db.GeneralPractitioners.FirstOrDefault();
            var spec = db.Specialists.FirstOrDefault();
            if (gp == null || spec == null) return;

            var patients = db.Patients
                .Where(p => p.GeneralPractitionerId == gp.GeneralPractitionerId)
                .ToList();

            if (patients.Count == 0) return;

            var baseTime = DateTime.UtcNow;
            for (int i = 0; i < 10; i++)
            {
                var pick = patients[i % patients.Count];
                db.HealthRecords.Add(new HealthRecord
                {
                    GeneralPractitionerId = gp.GeneralPractitionerId,
                    SpecialistId = spec.SpecialistId,
                    PatientId = pick.PatientId,
                    Content = $"Demo dossier toegang #{i + 1} voor patiënt {pick.PatientId}",
                    PermissionGivenAt = null  // Pending request (not yet sent)
                });
            }

            db.SaveChanges();
        }
    }
}
