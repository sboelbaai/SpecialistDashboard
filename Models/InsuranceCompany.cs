using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Swashbuckle.AspNetCore.Annotations;

namespace Server.Models
{
    public class InsuranceCompany
    {
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int InsuranceCompanyId { get; set; }

        [Required]
        [DefaultValue("Insurance Co.")]
        [SwaggerSchema(Description = "Voorbeeld: Insurance Co.")]
        public string Name { get; set; } = null!;

        public ICollection<Appointment>? Appointments { get; set; }
        [JsonIgnore]
        public ICollection<Patient>? Patients { get; set; }
    }
}
