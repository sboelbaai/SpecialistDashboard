using System.ComponentModel.DataAnnotations;

namespace Server.Models
{
    public class User
    {
        public int UserId { get; set; }

        public string FirstName { get; set; } = null!;
        public string? Infix { get; set; }
        public string LastName { get; set; } = null!;
        public string? Street { get; set; }
        public string? City { get; set; }
        public string? ZipCode { get; set; }
        public string Email { get; set; } = null!;
        public string? PhoneNumber { get; set; } = null!;
        public DateOnly? DateOfBirth { get; set; }
        public string PasswordHash { get; set; } = null!;
        public string Role { get; set; } = null!;

        // Navigation Properties
        public ICollection<Patient>? Patients { get; set; }
        public GeneralPractitioner? GeneralPractitioner { get; set; }
        public Specialist? Specialist { get; set; }
        public ICollection<RefreshToken>? RefreshTokens { get; set; }
        public ICollection<AuthenticationToken>? AuthenticationTokens { get; set; }
        public ICollection<Notification>? Notifications { get; set; }
        public ICollection<AuditTrail>? AuditTrails { get; set; }
    }
}