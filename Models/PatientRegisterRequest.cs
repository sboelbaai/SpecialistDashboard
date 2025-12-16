using System.ComponentModel.DataAnnotations;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel;

namespace Server.Models
{
    public class PatientRegisterRequest
    {
        [Required]
        [SwaggerSchema(Description = "Voorbeeld: test")]
        [DefaultValue("test")]
        public string FirstName { get; set; } = "test";

        [SwaggerSchema(Description = "Voorbeeld: van")]
        [DefaultValue(null)]
        public string? Infix { get; set; } = null;

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: Dijk")]
        [DefaultValue("Dijk")]
        public string LastName { get; set; } = "Dijk";

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: Dorpsstraat")]
        [DefaultValue("Dorpsstraat")]
        public string Street { get; set; } = "Dorpsstraat";

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 12A")]
        [DefaultValue("12A")]
        public string HouseNumber { get; set; } = "12A";

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: Groningen")]
        [DefaultValue("Groningen")]
        public string City { get; set; } = "Groningen";

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 9711AB")]
        [DefaultValue("9711AB")]
        public string ZipCode { get; set; } = "9711AB";

        [Required]
        [EmailAddress]
        [SwaggerSchema(Description = "Voorbeeld: test@example.com")]
        [DefaultValue("test@example.com")]
        public string Email { get; set; } = "test@example.com";

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: +31 6 12345678")]
        [DefaultValue("+31 6 12345678")]
        public string PhoneNumber { get; set; } = "+31 6 12345678";

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 1990-04-12")]
        [DefaultValue("1990-04-12")]
        public DateOnly DateOfBirth { get; set; } = DateOnly.Parse("1990-04-12");

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        [DefaultValue(1)]
        public int GeneralPractitionerId { get; set; } = 1;

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: 1")]
        [DefaultValue(1)]
        public int InsuranceCompanyId { get; set; } = 1;

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: SterkWachtwoord123!")]
        [DefaultValue("SterkWachtwoord123!")]
        public string Password { get; set; } = "SterkWachtwoord123!";
    }
}
