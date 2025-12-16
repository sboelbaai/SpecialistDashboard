using System.ComponentModel.DataAnnotations;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel;


namespace Server.Models
{
    public class LoginRequest
    {

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: test@example.com")]
        [DefaultValue("test@example.com")]
        public string Email { get; set; } = null!;

        [Required]
        [SwaggerSchema(Description = "Voorbeeld: test123")]
        [DefaultValue("SterkWachtwoord123!")]
        public string Password { get; set; } = null!;
    }
}