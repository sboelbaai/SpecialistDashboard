using Server.Data;
using Server.Services;

namespace Server.Seeders
{
    public static class DatabaseSeeder
    {
        public static void SeedAll(AppDbContext db, PasswordService passwordService)
        {
            UserSeeder.Seed(db, passwordService);
            GeneralPractitionerSeeder.Seed(db);
            InsuranceCompanySeeder.Seed(db);
            SpecialistSeeder.Seed(db);
            TreatmentSeeder.Seed(db);
            PatientSeeder.Seed(db);
            HealthRecordSeeder.Seed(db);
            CompletedResearchSeeder.Seed(db);
            ApprovedResearchSeeder.Seed(db);
            NotificationSeeder.Seed(db);
        }
    }
}
