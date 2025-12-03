using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class AuditTrail
    {
        public int AuditTrailId { get; set; }

        public string Action { get; set; } = null!;
        public DateTime OccurredAt { get; set; }

        // Foreign keys
        public int UserId { get; set; }

        // Navigation properties
        public User User { get; set; } = null!;

    }
}