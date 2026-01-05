using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Swashbuckle.AspNetCore.Annotations;

namespace Server.Models
{
    public class User
    {
        [Required]
        [DefaultValue(1)]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        public int UserId { get; set; }

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: Jan")]
        [DefaultValue("Jan")]
        public string FirstName { get; set; } = null!;
        
        [SwaggerSchema(Description = "Voorbeeld: van")]
        [DefaultValue("van")]
        public string? Infix { get; set; }
        
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: Dijk")]
        [DefaultValue("Dijk")]
        public string LastName { get; set; } = null!;
        
        [SwaggerSchema(Description = "Voorbeeld: Dorpsstraat")]
        [DefaultValue("Dorpsstraat")]
        public string? Street { get; set; }
        
        [SwaggerSchema(Description = "Voorbeeld: 12A")]
        [DefaultValue("12A")]
        public string? HouseNumber { get; set; }
        
        [SwaggerSchema(Description = "Voorbeeld: Groningen")]
        [DefaultValue("Groningen")]
        public string? City { get; set; }
        
        [SwaggerSchema(Description = "Voorbeeld: 9711AB")]
        [DefaultValue("9711AB")]
        public string? ZipCode { get; set; }
        
        [Required]
        [MaxLength(255)]
        [SwaggerSchema(Description = "Voorbeeld: test@example.com")]
        [DefaultValue("test@example.com")]
        public string Email { get; set; } = null!;
        
        [SwaggerSchema(Description = "Voorbeeld: +31 6 12345678")]
        [DefaultValue("+31 6 12345678")]
        public string? PhoneNumber { get; set; } = null!;
        
        [SwaggerSchema(Description = "Voorbeeld: 1990-04-12")]
        [DefaultValue("1990-04-12")]
        public DateOnly? DateOfBirth { get; set; }
        
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: SterkWachtwoord123!")]
        [DefaultValue("SterkWachtwoord123!")]
        public string PasswordHash { get; set; } = null!;
        
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: Patient")]
        [DefaultValue("Patient")]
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