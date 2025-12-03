using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class SpecialistTreatment
    {
        // Foreign Keys
        public int SpecialistId { get; set; }
        public int TreatmentId { get; set; }

        // Navigation Properties
        public Specialist? Specialist { get; set; }
        public Treatment? Treatment { get; set; }
    }
}