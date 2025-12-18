using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class HealthRecord
    {
        [Required]
        [DefaultValue(1)]
        public int HealthRecordId { get; set; }
        [DefaultValue(null)]
        public string? Content { get; set; }
        [DefaultValue("12/12/2023")]
        public DateTime? PermissionGivenAt { get; set; }

        // Foreign Keys
        public int GeneralPractitionerId { get; set; }
        public int SpecialistId { get; set; }
        public int PatientId { get; set; }

        // Navigation Properties
        public GeneralPractitioner GeneralPractitioner { get; set; } = null!;
        public Specialist Specialist { get; set; } = null!;
        public Patient Patient { get; set; } = null!;
    }
}