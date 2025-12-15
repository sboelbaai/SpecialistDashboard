using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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
        public User User { get; set; } = null!;
        public ICollection<Patient>? Patients { get; set; }
        public ICollection<Referral>? Referrals { get; set; }
        public ICollection<HealthRecord>? HealthRecords { get; set; }
    }
}