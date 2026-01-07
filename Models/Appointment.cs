using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Swashbuckle.AspNetCore.Annotations;

namespace Server.Models
{
    public class Appointment
    {
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int AppointmentId { get; set; }

        [Required]
        [DefaultValue("Planned")]
        [SwaggerSchema(Description = "Voorbeeld: Planned")]
        public string Status { get; set; } = null!;
        [Required]
        [DefaultValue("12/12/2023")]
        [SwaggerSchema(Description = "Voorbeeld: 12/12/2023")]
        public DateTime ScheduledAt { get; set; }
        [SwaggerSchema(Description = "Voorbeeld: Patient toont verbetering na behandeling")]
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