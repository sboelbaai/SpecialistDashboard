using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class RefreshToken
    {
        public int RefreshTokenId { get; set; }

        public string Token { get; set; } = null!;
        public DateTime? ExpiresAt { get; set; }

        // Foreign Keys
        public int? UserId { get; set; }

        // Navigation Properties
        public User? User { get; set; }
    }
}