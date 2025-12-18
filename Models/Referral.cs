using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel;

namespace Server.Models
{
    public class Referral
    {
        [Required]
        [DefaultValue(1)]
        public int ReferralId { get; set; }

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