using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Server.Models
{
    public class GeneralPractitioner
    {
        [Required]
        [DefaultValue(1)]
        public int GeneralPractitionerId { get; set; }
        [Required]
        [DefaultValue(1)]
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