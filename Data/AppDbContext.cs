using Microsoft.EntityFrameworkCore;
using Server.Models;

namespace Server.Data
{
      public class AppDbContext : DbContext
      {
            public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

            public DbSet<User> Users { get; set; } = null!;
            public DbSet<InsuranceCompany> InsuranceCompanies { get; set; } = null!;
            public DbSet<AuthenticationToken> AuthenticationTokens { get; set; } = null!;
            public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
            public DbSet<Patient> Patients { get; set; } = null!;
            public DbSet<Specialist> Specialists { get; set; } = null!;
            public DbSet<GeneralPractitioner> GeneralPractitioners { get; set; } = null!;
            public DbSet<SpecialistTreatment> SpecialistTreatments { get; set; } = null!;
            public DbSet<Treatment> Treatments { get; set; } = null!;
            public DbSet<Referral> Referrals { get; set; } = null!;
            public DbSet<Appointment> Appointments { get; set; } = null!;
            public DbSet<AppointmentResultPermission> AppointmentResultPermissions { get; set; } = null!;
            public DbSet<AuditTrail> AuditTrails { get; set; } = null!;
            public DbSet<HealthRecord> HealthRecords { get; set; } = null!;
            public DbSet<Bill> Bills { get; set; } = null!;
            public DbSet<Notification> Notifications { get; set; } = null!;

            protected override void OnModelCreating(ModelBuilder modelBuilder)
            {
                  base.OnModelCreating(modelBuilder);

                  // ----------------------------------------------------------------
                  // 1. RELATIONSHIPS & CONSTRAINTS
                  // ----------------------------------------------------------------
                  modelBuilder.Entity<SpecialistTreatment>(entity =>
                  {
                        entity.HasKey(st => new { st.SpecialistId, st.TreatmentId });

                        entity.HasOne(st => st.Specialist)
                        .WithMany(s => s.SpecialistTreatments)
                        .HasForeignKey(st => st.SpecialistId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(st => st.Treatment)
                        .WithMany(t => t.SpecialistTreatments)
                        .HasForeignKey(st => st.TreatmentId)
                        .OnDelete(DeleteBehavior.Restrict);
                  });

                  modelBuilder.Entity<GeneralPractitioner>(entity =>
                  {
                        entity.HasOne(gp => gp.User)
                        .WithOne(u => u.GeneralPractitioner)
                        .HasForeignKey<GeneralPractitioner>(gp => gp.UserId)
                        .OnDelete(DeleteBehavior.Restrict);
                  });

                  modelBuilder.Entity<Specialist>(entity =>
                  {
                        entity.HasOne(s => s.User)
                        .WithOne(u => u.Specialist)
                        .HasForeignKey<Specialist>(s => s.UserId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.Property(s => s.Specialty).HasColumnType("nvarchar(50)").IsRequired();
                  });

                  modelBuilder.Entity<Patient>(entity =>
                  {
                        entity.HasOne(p => p.User)
                        .WithMany(u => u.Patients)
                        .HasForeignKey(p => p.UserId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(p => p.GeneralPractitioner)
                       .WithMany(gp => gp.Patients)
                       .HasForeignKey(p => p.GeneralPractitionerId)
                       .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(p => p.InsuranceCompany)
                        .WithMany(ic => ic.Patients)
                        .HasForeignKey(p => p.InsuranceCompanyId)
                        .OnDelete(DeleteBehavior.Restrict);
                  });

                  modelBuilder.Entity<RefreshToken>(entity =>
                  {
                        entity.HasOne(rt => rt.User)
                        .WithMany(u => u.RefreshTokens)
                        .HasForeignKey(rt => rt.UserId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.Property(rt => rt.ExpiresAt).HasColumnType("datetime2");
                        entity.Property(rt => rt.Token).HasColumnType("nvarchar(300)").IsRequired();
                  });

                  modelBuilder.Entity<AuthenticationToken>(entity =>
                  {
                        entity.HasOne(at => at.User)
                        .WithMany(u => u.AuthenticationTokens)
                        .HasForeignKey(at => at.UserId)
                        .OnDelete(DeleteBehavior.Restrict);
                  });

                  modelBuilder.Entity<Notification>(entity =>
                  {
                        entity.HasOne(n => n.User)
                        .WithMany(u => u.Notifications)
                        .HasForeignKey(n => n.UserId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.Property(n => n.Title).HasColumnType("nvarchar(100)");
                        entity.Property(n => n.Message).HasColumnType("nvarchar(500)");
                        entity.Property(n => n.Type).HasColumnType("nvarchar(50)");
                        entity.Property(n => n.CreatedAt).HasColumnType("datetime2").IsRequired();
                        entity.Property(n => n.ReadAt).HasColumnType("datetime2");
                  });

                  modelBuilder.Entity<AuditTrail>(entity =>
                  {
                        entity.HasOne(a => a.User)
                        .WithMany(u => u.AuditTrails)
                        .HasForeignKey(a => a.UserId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.Property(a => a.Action).HasColumnType("nvarchar(100)");
                        entity.Property(a => a.OccurredAt).HasColumnType("datetime2");
                  });

                  modelBuilder.Entity<Referral>(entity =>
                  {
                        entity.HasOne(r => r.GeneralPractitioner)
                        .WithMany(gp => gp.Referrals)
                        .HasForeignKey(r => r.GeneralPractitionerId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(r => r.Patient)
                        .WithMany(p => p.Referrals)
                        .HasForeignKey(r => r.PatientId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(r => r.Treatment)
                        .WithMany(t => t.Referrals)
                        .HasForeignKey(r => r.TreatmentId)
                        .OnDelete(DeleteBehavior.Restrict);
                  });

                  modelBuilder.Entity<Appointment>(entity =>
                  {
                        entity.HasOne(a => a.Treatment)
                        .WithMany(t => t.Appointments)
                        .HasForeignKey(a => a.TreatmentId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(a => a.Specialist)
                        .WithMany(s => s.Appointments)
                        .HasForeignKey(a => a.SpecialistId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(a => a.Patient)
                        .WithMany(p => p.Appointments)
                        .HasForeignKey(a => a.PatientId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(a => a.InsuranceCompany)
                        .WithMany(ic => ic.Appointments)
                        .HasForeignKey(a => a.InsuranceCompanyId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(a => a.Referral)
                        .WithMany(r => r.Appointments)
                        .HasForeignKey(a => a.ReferralId)
                        .OnDelete(DeleteBehavior.SetNull);

                        entity.Property(a => a.Status).HasColumnType("nvarchar(50)").IsRequired();
                        entity.Property(a => a.ScheduledAt).HasColumnType("datetime2");
                        entity.Property(a => a.Results).HasColumnType("nvarchar(max)");
                  });

                  modelBuilder.Entity<Bill>(entity =>
                  {
                        entity.HasOne(b => b.Appointment)
                        .WithOne(a => a.Bill)
                        .HasForeignKey<Bill>(b => b.AppointmentId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.Property(b => b.PaymentStatus).HasColumnType("nvarchar(50)").IsRequired();
                  });

                  modelBuilder.Entity<AppointmentResultPermission>(entity =>
                  {
                        entity.HasOne(p => p.Appointment)
                        .WithMany(a => a.ResultPermissions)
                        .HasForeignKey(p => p.AppointmentId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(p => p.Sender)
                        .WithMany()
                        .HasForeignKey(p => p.SenderId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(p => p.Receiver)
                        .WithMany()
                        .HasForeignKey(p => p.ReceiverId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.Property(p => p.PermissionGivenAt).HasColumnType("datetime2");
                  });

                  modelBuilder.Entity<HealthRecord>(entity =>
                  {
                        entity.HasOne(h => h.GeneralPractitioner)
                        .WithMany(gp => gp.HealthRecords)
                        .HasForeignKey(h => h.GeneralPractitionerId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(h => h.Specialist)
                        .WithMany(s => s.HealthRecords)
                        .HasForeignKey(h => h.SpecialistId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.HasOne(h => h.Patient)
                        .WithMany(p => p.HealthRecords)
                        .HasForeignKey(h => h.PatientId)
                        .OnDelete(DeleteBehavior.Restrict);

                        entity.Property(h => h.Content).HasColumnType("nvarchar(max)");
                        entity.Property(h => h.PermissionGivenAt).HasColumnType("datetime2");
                  });

                  modelBuilder.Entity<Treatment>(entity =>
                  {
                        entity.Property(t => t.Price)
                        .HasColumnType("decimal(8,2)");
                        entity.Property(t => t.Name).HasColumnType("nvarchar(100)").IsRequired();
                        entity.Property(t => t.DurationInMinutes).HasColumnType("int").IsRequired();
                        entity.Property(t => t.Description).HasColumnType("nvarchar(max)");
                  });

                  modelBuilder.Entity<InsuranceCompany>(entity =>
                  {
                        entity.Property(ic => ic.Name).HasColumnType("nvarchar(100)").IsRequired();
                  });

                  modelBuilder.Entity<User>(entity =>
                  {
                        entity.Property(u => u.FirstName).HasColumnType("nvarchar(50)").IsRequired();
                        entity.Property(u => u.Infix).HasColumnType("nvarchar(20)");
                        entity.Property(u => u.LastName).HasColumnType("nvarchar(50)").IsRequired();
                        entity.Property(u => u.Street).HasColumnType("nvarchar(100)");
                        entity.Property(u => u.HouseNumber).HasColumnType("nvarchar(10)");
                        entity.Property(u => u.City).HasColumnType("nvarchar(50)");
                        entity.Property(u => u.ZipCode).HasColumnType("nvarchar(20)");
                        entity.Property(u => u.Email).HasColumnType("nvarchar(100)").IsRequired();
                        entity.Property(u => u.PhoneNumber).HasColumnType("nvarchar(20)");
                        entity.Property(u => u.DateOfBirth).HasColumnType("date");
                        entity.Property(u => u.PasswordHash).HasColumnType("nvarchar(300)").IsRequired();
                        entity.Property(u => u.Role).HasColumnType("nvarchar(50)").IsRequired();

                        entity.HasIndex(u => u.Email).IsUnique();
                  });

                  // ----------------------------------------------------------------
                  // DYNAMIC SQLITE COMPATIBILITY OVERRIDE
                  // ----------------------------------------------------------------
                  // If the provider is SQLite, we override the SQL Server specific types
                  // to prevent syntax errors like 'near "max": syntax error'.
                  if (Database.IsSqlite())
                  {
                        foreach (var entity in modelBuilder.Model.GetEntityTypes())
                        {
                              foreach (var property in entity.GetProperties())
                              {

                                    if (property.IsPrimaryKey() && property.ClrType == typeof(int))
                                    {
                                          property.SetColumnType("INTEGER");
                                    }
                                    var currentType = property.GetColumnType();

                                    if (currentType != null)
                                    {
                                          // Map nvarchar (any size or max) to SQLite TEXT
                                          if (currentType.Contains("nvarchar"))
                                          {
                                                property.SetColumnType("TEXT");
                                          }

                                          // Map SQL Server date types to SQLite TEXT
                                          if (currentType == "datetime2" || currentType == "date")
                                          {
                                                property.SetColumnType("TEXT");
                                          }
                                    }
                              }
                        }
                  }
            }
      }
}