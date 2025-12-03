using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class Bill
    {
        public int BillId { get; set; }

        public string PaymentStatus { get; set; } = null!;

        // Foreign keys
        public int AppointmentId { get; set; }

        // Navigation property
        public Appointment Appointment { get; set; } = null!;
    }
}