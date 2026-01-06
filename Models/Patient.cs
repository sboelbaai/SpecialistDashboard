using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Swashbuckle.AspNetCore.Annotations;

namespace Server.Models
{
    public class Patient
    {
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int PatientId { get; set; }

        // Foreign Keys
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int UserId { get; set; }
        
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int GeneralPractitionerId { get; set; }
        
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int InsuranceCompanyId { get; set; }

        // Navigation Properties
        [JsonIgnore]
        public GeneralPractitioner GeneralPractitioner { get; set; } = null!;
        public User User { get; set; } = null!;
        public ICollection<Appointment>? Appointments { get; set; }
        public ICollection<Referral>? Referrals { get; set; }
        public ICollection<HealthRecord>? HealthRecords { get; set; }
        
        [JsonIgnore]
        public InsuranceCompany InsuranceCompany { get; set; } = null!;
    }
}