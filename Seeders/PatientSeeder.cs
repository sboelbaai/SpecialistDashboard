using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class PatientSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.Patients.Any()) return;

            var patientUsers = db.Users.Where(u => u.Role == "Patient").ToList();
            var gps = db.GeneralPractitioners.ToList();
            var insurance = db.InsuranceCompanies.First();

            foreach (var user in patientUsers)
            {
                db.Patients.Add(new Patient
                {
                    UserId = user.UserId,
                    GeneralPractitionerId = gps.First().GeneralPractitionerId,
                    InsuranceCompanyId = insurance.InsuranceCompanyId
                });
            }

            db.SaveChanges();
        }
    }
}
