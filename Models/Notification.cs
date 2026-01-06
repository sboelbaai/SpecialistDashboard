using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Swashbuckle.AspNetCore.Annotations;

namespace Server.Models
{
    public class Notification
    {
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int NotificationId { get; set; }
        
        [SwaggerSchema(Description = "Voorbeeld: 'Nieuwe bericht ontvangen'")]
        public string? Title { get; set; }
        
        [SwaggerSchema(Description = "Voorbeeld: 'Je hebt een nieuw bericht van je huisarts ontvangen.'")]
        public string? Message { get; set; }
        
        [SwaggerSchema(Description = "Voorbeeld: alert")]
        public string? Type { get; set; }
        
        [Required]
        [DefaultValue("12/12/2023")]
        [SwaggerSchema(Description = "Voorbeeld: 12/12/2023")]
        public DateTime CreatedAt { get; set; }
       
        [SwaggerSchema(Description = "Voorbeeld: 12/12/2023")]
        public DateTime? ReadAt { get; set; }

        // Foreign Key
        public int UserId { get; set; }

        // Navigation Property
        public User User { get; set; } = null!;
    }
}