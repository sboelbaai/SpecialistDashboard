using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Server.Models
{
    public class AuthenticationToken
    {
        public int AuthenticationTokenId { get; set; }

        // Foreign Keys
        public int? UserId { get; set; }

        // Navigation Properties
        public User? User { get; set; }
    }
}