using Microsoft.EntityFrameworkCore;
using Server.Models;

namespace Server.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<InsuranceCompany> InsuranceCompanies => Set<InsuranceCompany>();
        public DbSet<AuthenticationToken> AuthenticationTokens => Set<AuthenticationToken>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<Patient> Patients => Set<Patient>();
        public DbSet<Specialist> Specialists => Set<Specialist>();
        public DbSet<GeneralPractitioner> GeneralPractitioners => Set<GeneralPractitioner>();
        public DbSet<SpecialistTreatment> SpecialistTreatments => Set<SpecialistTreatment>();
        public DbSet<Treatment> Treatments => Set<Treatment>();
        public DbSet<Referral> Referrals => Set<Referral>();
        public DbSet<Appointment> Appointments => Set<Appointment>();
        public DbSet<AppointmentResultPermission> AppointmentResultPermissions => Set<AppointmentResultPermission>();
        public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();
        public DbSet<HealthRecord> HealthRecords => Set<HealthRecord>();
        public DbSet<Bill> Bills => Set<Bill>();
        public DbSet<Notification> Notifications => Set<Notification>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ----------------------------------------------------------------
            // SpecialistTreatment (many-to-many)
            // ----------------------------------------------------------------
            modelBuilder.Entity<SpecialistTreatment>(entity =>
            {
                entity.HasKey(e => new { e.SpecialistId, e.TreatmentId });

                entity.HasOne(e => e.Specialist)
                    .WithMany(s => s.SpecialistTreatments)
                    .HasForeignKey(e => e.SpecialistId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Treatment)
                    .WithMany(t => t.SpecialistTreatments)
                    .HasForeignKey(e => e.TreatmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ----------------------------------------------------------------
            // User relations
            // ----------------------------------------------------------------
            modelBuilder.Entity<GeneralPractitioner>(entity =>
            {
                entity.HasOne(e => e.User)
                    .WithOne(u => u.GeneralPractitioner)
                    .HasForeignKey<GeneralPractitioner>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Specialist>(entity =>
            {
                entity.HasOne(e => e.User)
                    .WithOne(u => u.Specialist)
                    .HasForeignKey<Specialist>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.Specialty)
                    .HasMaxLength(50)
                    .IsRequired();
            });

            // ----------------------------------------------------------------
            // Patient
            // ----------------------------------------------------------------
            modelBuilder.Entity<Patient>(entity =>
            {
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Patients)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.GeneralPractitioner)
                    .WithMany(gp => gp.Patients)
                    .HasForeignKey(e => e.GeneralPractitionerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.InsuranceCompany)
                    .WithMany(ic => ic.Patients)
                    .HasForeignKey(e => e.InsuranceCompanyId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ----------------------------------------------------------------
            // Tokens
            // ----------------------------------------------------------------
            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasOne(e => e.User)
                    .WithMany(u => u.RefreshTokens)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.Token)
                    .HasMaxLength(300)
                    .IsRequired();
            });

            modelBuilder.Entity<AuthenticationToken>(entity =>
            {
                entity.HasOne(e => e.User)
                    .WithMany(u => u.AuthenticationTokens)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ----------------------------------------------------------------
            // Notification
            // ----------------------------------------------------------------
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Notifications)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.Title).HasMaxLength(100);
                entity.Property(e => e.Message).HasMaxLength(500);
                entity.Property(e => e.Type).HasMaxLength(50);
                entity.Property(e => e.CreatedAt).IsRequired();
            });

            // ----------------------------------------------------------------
            // AuditTrail
            // ----------------------------------------------------------------
            modelBuilder.Entity<AuditTrail>(entity =>
            {
                entity.HasOne(e => e.User)
                    .WithMany(u => u.AuditTrails)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.Action).HasMaxLength(100);
            });

            // ----------------------------------------------------------------
            // Referral
            // ----------------------------------------------------------------
            modelBuilder.Entity<Referral>(entity =>
            {
                entity.HasOne(e => e.GeneralPractitioner)
                    .WithMany(gp => gp.Referrals)
                    .HasForeignKey(e => e.GeneralPractitionerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Patient)
                    .WithMany(p => p.Referrals)
                    .HasForeignKey(e => e.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Treatment)
                    .WithMany(t => t.Referrals)
                    .HasForeignKey(e => e.TreatmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ----------------------------------------------------------------
            // Appointment
            // ----------------------------------------------------------------
            modelBuilder.Entity<Appointment>(entity =>
            {
                entity.HasOne(e => e.Treatment)
                    .WithMany(t => t.Appointments)
                    .HasForeignKey(e => e.TreatmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Specialist)
                    .WithMany(s => s.Appointments)
                    .HasForeignKey(e => e.SpecialistId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Patient)
                    .WithMany(p => p.Appointments)
                    .HasForeignKey(e => e.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.InsuranceCompany)
                    .WithMany(ic => ic.Appointments)
                    .HasForeignKey(e => e.InsuranceCompanyId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Referral)
                    .WithMany(r => r.Appointments)
                    .HasForeignKey(e => e.ReferralId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.Property(e => e.Status)
                    .HasMaxLength(50)
                    .IsRequired();
            });

            // ----------------------------------------------------------------
            // Bill
            // ----------------------------------------------------------------
            modelBuilder.Entity<Bill>(entity =>
            {
                entity.HasOne(e => e.Appointment)
                    .WithOne(a => a.Bill)
                    .HasForeignKey<Bill>(e => e.AppointmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.PaymentStatus)
                    .HasMaxLength(50)
                    .IsRequired();
            });

            // ----------------------------------------------------------------
            // AppointmentResultPermission
            // ----------------------------------------------------------------
            modelBuilder.Entity<AppointmentResultPermission>(entity =>
            {
                entity.HasOne(e => e.Appointment)
                    .WithMany(a => a.ResultPermissions)
                    .HasForeignKey(e => e.AppointmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Sender)
                    .WithMany()
                    .HasForeignKey(e => e.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Receiver)
                    .WithMany()
                    .HasForeignKey(e => e.ReceiverId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ----------------------------------------------------------------
            // HealthRecord
            // ----------------------------------------------------------------
            modelBuilder.Entity<HealthRecord>(entity =>
            {
                entity.HasOne(e => e.GeneralPractitioner)
                    .WithMany(gp => gp.HealthRecords)
                    .HasForeignKey(e => e.GeneralPractitionerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Specialist)
                    .WithMany(s => s.HealthRecords)
                    .HasForeignKey(e => e.SpecialistId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Patient)
                    .WithMany(p => p.HealthRecords)
                    .HasForeignKey(e => e.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ----------------------------------------------------------------
            // Treatment
            // ----------------------------------------------------------------
            modelBuilder.Entity<Treatment>(entity =>
            {
                entity.Property(e => e.Price)
                    .HasPrecision(8, 2);

                entity.Property(e => e.Name)
                    .HasMaxLength(100)
                    .IsRequired();
            });

            // ----------------------------------------------------------------
            // InsuranceCompany
            // ----------------------------------------------------------------
            modelBuilder.Entity<InsuranceCompany>(entity =>
            {
                entity.Property(e => e.Name)
                    .HasMaxLength(100)
                    .IsRequired();
            });

            // ----------------------------------------------------------------
            // User
            // ----------------------------------------------------------------
            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(e => e.FirstName).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Infix).HasMaxLength(20);
                entity.Property(e => e.LastName).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Street).HasMaxLength(100);
                entity.Property(e => e.HouseNumber).HasMaxLength(10);
                entity.Property(e => e.City).HasMaxLength(50);
                entity.Property(e => e.ZipCode).HasMaxLength(20);
                entity.Property(e => e.Email).HasMaxLength(100).IsRequired();
                entity.Property(e => e.PhoneNumber).HasMaxLength(20);
                entity.Property(e => e.PasswordHash).HasMaxLength(300).IsRequired();
                entity.Property(e => e.Role).HasMaxLength(50).IsRequired();

                entity.HasIndex(e => e.Email).IsUnique();
            });
        }
    }
}
