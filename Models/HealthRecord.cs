using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class HealthRecord
    {
        public int HealthRecordId { get; set; }

        public string? Content { get; set; }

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