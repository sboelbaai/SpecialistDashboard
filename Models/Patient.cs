using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Server.Models
{
    public class Patient
    {
        public int PatientId { get; set; }

        // Foreign Keys
        public int UserId { get; set; }
        public int GeneralPractitionerId { get; set; }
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