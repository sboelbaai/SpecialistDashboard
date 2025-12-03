using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class Appointment
    {
        public int AppointmentId { get; set; }

        public string Status { get; set; } = null!;
        public DateTime ScheduledAt { get; set; }
        public string? Results { get; set; }

        // Foreign keys
        public int TreatmentId { get; set; }
        public int SpecialistId { get; set; }
        public int PatientId { get; set; }
        public int InsuranceCompanyId { get; set; }
        public int? ReferralId { get; set; }

        // Navigation properties
        public Treatment Treatment { get; set; } = null!;
        public Specialist Specialist { get; set; } = null!;
        public Patient Patient { get; set; } = null!;
        public InsuranceCompany InsuranceCompany { get; set; } = null!;
        public Referral? Referral { get; set; }
        public Bill? Bill { get; set; }
        public ICollection<AppointmentResultPermission>? ResultPermissions { get; set; }
    }
}