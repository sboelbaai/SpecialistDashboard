using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Swashbuckle.AspNetCore.Annotations;

namespace Server.Models
{
    public class CreateAppointmentRequest
    {
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        [DefaultValue(1)]
        public int SpecialistId { get; set; }
        
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        [DefaultValue(1)]
        public int PatientId { get; set; }
        
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        [DefaultValue(1)]
        public int TreatmentId { get; set; }
        
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        [DefaultValue(1)]
        public int ReferralId { get; set; }
        
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 2016-01-01")]
        [DefaultValue("2016-01-01")]
        public DateTime ScheduledAt { get; set; }
    }
}