using Server.Data;
using Server.Models;

namespace Server.Seeders
{
    public static class InsuranceCompanySeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.InsuranceCompanies.Any()) return;

            db.InsuranceCompanies.AddRange(new List<InsuranceCompany>
            {
                new InsuranceCompany { Name = "HealthPlus" },
                new InsuranceCompany { Name = "MediCare" }
            });

            db.SaveChanges();
        }
    }
}
