using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel;

namespace Server.Models
{
    public class Referral
    {
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int ReferralId { get; set; }
      
        [Required]
        [DefaultValue("12/12/2023")]
        [SwaggerSchema(Description = "Voorbeeld: 12/12/2023")]
        public DateTime CreatedAt { get; set; }
      
        [SwaggerSchema(Description = "Voorbeeld: 01/01/2024")]
        public DateTime? UsedDate { get; set; }

        // Foreign keys
        public int GeneralPractitionerId { get; set; }
        public int PatientId { get; set; }
        public int TreatmentId { get; set; }

        // Navigation properties
        public GeneralPractitioner GeneralPractitioner { get; set; } = null!;
        public Patient Patient { get; set; } = null!;
        public Treatment Treatment { get; set; } = null!;
        public ICollection<Appointment>? Appointments { get; set; }
    }
}