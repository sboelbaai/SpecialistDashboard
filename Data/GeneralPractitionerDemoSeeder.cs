using Microsoft.EntityFrameworkCore;
using Server.Models;

namespace Server.Data
{
    public static class GeneralPractitionerDemoSeeder
    {
        // Seeds just enough data to make GeneralPractitionerController endpoints return items
        public static async Task SeedAsync(AppDbContext db, ILogger logger)
        {
            await db.Database.MigrateAsync();

            // If there are already health records and completed appointments, skip
            var hasHr = await db.HealthRecords.AnyAsync();
            var hasAppt = await db.Appointments.AnyAsync(a => a.Results != null || a.Status == "Completed");
            if (hasHr && hasAppt)
            {
                logger.LogInformation("GP demo seed skipped: data already present.");
                return;
            }

            // Ensure base entities exist
            var gpUser = await db.Users.FirstOrDefaultAsync(u => u.Role == "GeneralPractitioner")
                        ?? db.Users.Add(new User
                        {
                            FirstName = "Alice",
                            LastName = "DemoGP",
                            Email = "alice.gp.demo@dzh.nl",
                            PasswordHash = "HASH",
                            Role = "GeneralPractitioner"
                        }).Entity;

            var specUser = await db.Users.FirstOrDefaultAsync(u => u.Role == "Specialist")
                        ?? db.Users.Add(new User
                        {
                            FirstName = "Bob",
                            LastName = "DemoSpec",
                            Email = "bob.spec.demo@dzh.nl",
                            PasswordHash = "HASH",
                            Role = "Specialist"
                        }).Entity;

            var patUser = await db.Users.FirstOrDefaultAsync(u => u.Role == "Patient")
                        ?? db.Users.Add(new User
                        {
                            FirstName = "John",
                            LastName = "DemoPat",
                            Email = "john.demo@dzh.nl",
                            PasswordHash = "HASH",
                            Role = "Patient"
                        }).Entity;

            await db.SaveChangesAsync();

            var gp = await db.GeneralPractitioners.FirstOrDefaultAsync()
                     ?? db.GeneralPractitioners.Add(new GeneralPractitioner { UserId = gpUser.UserId }).Entity;
            var spec = await db.Specialists.FirstOrDefaultAsync()
                      ?? db.Specialists.Add(new Specialist { UserId = specUser.UserId, Specialty = "Cardiology" }).Entity;
            await db.SaveChangesAsync();

            // Create insurance company BEFORE patients
            var insurance = await db.InsuranceCompanies.FirstOrDefaultAsync()
                           ?? db.InsuranceCompanies.Add(new InsuranceCompany { Name = "Demo Insurance" }).Entity;
            await db.SaveChangesAsync();

            var patient = await db.Patients.FirstOrDefaultAsync(p => p.GeneralPractitionerId == gp.GeneralPractitionerId)
                          ?? db.Patients.Add(new Patient { UserId = patUser.UserId, GeneralPractitionerId = gp.GeneralPractitionerId, InsuranceCompanyId = insurance.InsuranceCompanyId }).Entity;
            await db.SaveChangesAsync();

            // Ensure at least two patients for variety
            var gpPatientCount = await db.Patients.CountAsync(p => p.GeneralPractitionerId == gp.GeneralPractitionerId);
            if (gpPatientCount < 2)
            {
                var patUser2 = db.Users.Add(new User
                {
                    FirstName = "Jane",
                    LastName = "DemoPat",
                    Email = "jane.demo@dzh.nl",
                    PasswordHash = "HASH",
                    Role = "Patient"
                }).Entity;
                await db.SaveChangesAsync();

                db.Patients.Add(new Patient { UserId = patUser2.UserId, GeneralPractitionerId = gp.GeneralPractitionerId, InsuranceCompanyId = insurance.InsuranceCompanyId });
                await db.SaveChangesAsync();
            }

            var treatment = await db.Treatments.FirstOrDefaultAsync()
                           ?? db.Treatments.Add(new Treatment { Name = "Echocardiogram", DurationInMinutes = 30, Price = 100m, Description = "Demo Echo" }).Entity;
            await db.SaveChangesAsync();

            if (!await db.SpecialistTreatments.AnyAsync(st => st.SpecialistId == spec.SpecialistId && st.TreatmentId == treatment.TreatmentId))
            {
                db.SpecialistTreatments.Add(new SpecialistTreatment { SpecialistId = spec.SpecialistId, TreatmentId = treatment.TreatmentId });
                await db.SaveChangesAsync();
            }

            // Referral to tie GP/Patient/Treatment
            var referral = await db.Referrals.FirstOrDefaultAsync(r => r.PatientId == patient.PatientId && r.TreatmentId == treatment.TreatmentId)
                           ?? db.Referrals.Add(new Referral { GeneralPractitionerId = gp.GeneralPractitionerId, PatientId = patient.PatientId, TreatmentId = treatment.TreatmentId }).Entity;
            await db.SaveChangesAsync();

            // HealthRecords for recent-dossier-requests (ensure at least N, default 20)
            var targetHr = 20;
            var envHr = Environment.GetEnvironmentVariable("GP_DEMO_HEALTHRECORDS");
            if (int.TryParse(envHr, out var parsedHr) && parsedHr > 0)
            {
                targetHr = parsedHr;
            }

            var hrCount = await db.HealthRecords.CountAsync(hr => hr.GeneralPractitionerId == gp.GeneralPractitionerId);
            if (hrCount < targetHr)
            {
                var baseTime = DateTime.UtcNow;
                var gpPatients = await db.Patients.Where(p => p.GeneralPractitionerId == gp.GeneralPractitionerId).ToListAsync();
                for (int i = hrCount; i < targetHr; i++)
                {
                    var pick = gpPatients[i % gpPatients.Count];
                    db.HealthRecords.Add(new HealthRecord
                    {
                        PatientId = pick.PatientId,
                        GeneralPractitionerId = gp.GeneralPractitionerId,
                        SpecialistId = spec.SpecialistId,
                        Content = $"Demo dossier toegang #{i + 1} voor patiënt {pick.PatientId}",
                        PermissionGivenAt = baseTime.AddMinutes(-(i + 1) * 3)
                    });
                }
                await db.SaveChangesAsync();
            }

            // Completed Appointments for recent-completed-research (ensure at least 6) + bills
            var apptCount = await db.Appointments.CountAsync(a => a.PatientId == patient.PatientId && a.Status == "Completed");
            if (apptCount < 6)
            {
                var baseTime = DateTime.UtcNow;
                for (int i = apptCount; i < 6; i++)
                {
                    var appt = db.Appointments.Add(new Appointment
                    {
                        PatientId = patient.PatientId,
                        SpecialistId = spec.SpecialistId,
                        TreatmentId = treatment.TreatmentId,
                        InsuranceCompanyId = insurance.InsuranceCompanyId,
                        ReferralId = referral.ReferralId,
                        Status = "Completed",
                        ScheduledAt = baseTime.AddHours(-(i + 1)),
                        Results = $"Demo onderzoeksresultaat #{i + 1}: alles in orde"
                    }).Entity;
                    await db.SaveChangesAsync();

                    db.Bills.Add(new Bill { AppointmentId = appt.AppointmentId, PaymentStatus = (i % 3 == 0 ? "Pending" : "Paid") });
                    await db.SaveChangesAsync();
                }
            }

            logger.LogInformation("GP demo seed completed: minimal linked data created.");
        }
    }
}
