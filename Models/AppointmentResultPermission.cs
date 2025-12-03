using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class AppointmentResultPermission
    {
        public int AppointmentResultPermissionId { get; set; }

        public DateTime? PermissionGivenAt { get; set; }

        // Foreign keys
        public int? AppointmentId { get; set; }
        public int? SenderId { get; set; }
        public int? ReceiverId { get; set; }

        // Navigation properties
        public Appointment? Appointment { get; set; }
        public Specialist? Sender { get; set; }
        public Specialist? Receiver { get; set; }
    }
}