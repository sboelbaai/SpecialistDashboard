using System.ComponentModel.DataAnnotations;

namespace Server.Models
{
    public class Treatment
    {
        public int TreatmentId { get; set; }

        public string Name { get; set; } = null!;
        public int DurationInMinutes { get; set; }
        public decimal? Price { get; set; }
        public string? Description { get; set; }

        // Navigation properties
        public ICollection<SpecialistTreatment>? SpecialistTreatments { get; set; }
        public ICollection<Referral>? Referrals { get; set; }
        public ICollection<Appointment>? Appointments { get; set; }
    }
}