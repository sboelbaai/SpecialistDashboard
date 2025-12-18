using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Server.Models
{
    public class User
    {
        public int UserId { get; set; }

        public string FirstName { get; set; } = null!;
        public string? Infix { get; set; }
        public string LastName { get; set; } = null!;
        public string? Street { get; set; }
        public string? HouseNumber { get; set; }
        public string? City { get; set; }
        public string? ZipCode { get; set; }
        
        [MaxLength(255)]
        public string Email { get; set; } = null!;
        
        public string? PhoneNumber { get; set; } = null!;
        public DateOnly? DateOfBirth { get; set; }
        public string PasswordHash { get; set; } = null!;
        public string Role { get; set; } = null!;

        // Navigation Properties
        [JsonIgnore]
        public ICollection<Patient>? Patients { get; set; }
        [JsonIgnore]
        public GeneralPractitioner? GeneralPractitioner { get; set; }
        [JsonIgnore]
        public Specialist? Specialist { get; set; }
        [JsonIgnore]
        public ICollection<RefreshToken>? RefreshTokens { get; set; }
        [JsonIgnore]
        public ICollection<AuthenticationToken>? AuthenticationTokens { get; set; }
        [JsonIgnore]
        public ICollection<Notification>? Notifications { get; set; }
        [JsonIgnore]
        public ICollection<AuditTrail>? AuditTrails { get; set; }
    }
}