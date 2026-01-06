using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Swashbuckle.AspNetCore.Annotations;

namespace Server.Models
{
    public class RefreshToken
    {
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int RefreshTokenId { get; set; }

        [Required]
        [DefaultValue("okiCLJv9QB1XQC80YIm5zCswl9oFq1d0kF+u3W0q4r8GQI1g85FQHUjCnGLkRez1TJfg8iTlX3wLrCze/Kv8LQ==")]
        [SwaggerSchema(Description = "Voorbeeld: okiCLJv9QB1XQC80YIm5zCswl9oFq1d0kF+u3W0q4r8GQI1g85FQHUjCnGLkRez1TJfg8iTlX3wLrCze/Kv8LQ==")]
        public string Token { get; set; } = null!;
        [DefaultValue("2025-12-19T14:18:11.8981356Z")]
        [SwaggerSchema(Description = "Voorbeeld = 2025-12-19T14:18:11.8981356Z")]
        public DateTime? ExpiresAt { get; set; }

        // Foreign Keys
        public int? UserId { get; set; }

        // Navigation Properties
        public User? User { get; set; }
    }
}