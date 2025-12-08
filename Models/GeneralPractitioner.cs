using System.Text.Json.Serialization;

namespace Server.Models
{
    public class GeneralPractitioner
    {
        public int GeneralPractitionerId { get; set; }

        public int UserId { get; set; }

        // Navigation Properties
        [JsonIgnore]
        public User User { get; set; } = null!;
        [JsonIgnore]
        public ICollection<Patient>? Patients { get; set; }
        public ICollection<Referral>? Referrals { get; set; }
        public ICollection<HealthRecord>? HealthRecords { get; set; }
    }
}