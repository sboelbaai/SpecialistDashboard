using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Server.Models
{
    public class InsuranceCompany
    {
        public int InsuranceCompanyId { get; set; }

        public string? Name { get; set; }

        public ICollection<Appointment>? Appointments { get; set; }
        [JsonIgnore]
        public ICollection<Patient>? Patients { get; set; }
    }
}
