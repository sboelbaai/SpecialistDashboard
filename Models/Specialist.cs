using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class Specialist
    {
        public int SpecialistId { get; set; }

        public string Specialty { get; set; } = null!;

        // Foreign Keys
        public int UserId { get; set; }

        // Navigation Properties
        public User ?User { get; set; }
        public ICollection<SpecialistTreatment>? SpecialistTreatments { get; set; }
        public ICollection<Appointment>? Appointments { get; set; }
        public ICollection<HealthRecord>? HealthRecords { get; set; }
    }
}