using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Server.Services;
using Microsoft.AspNetCore.Authorization;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public partial class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly TokenService _tokenService;
        private readonly PasswordService _passwordService;

        public AuthController(AppDbContext db, TokenService tokenService, PasswordService passwordService)
        {
            _db = db;
            _tokenService = tokenService;
            _passwordService = passwordService;
        }

        // ----------------------------------------------------------------
        // NEW METHOD: SWAGGER SPECIFIC LOGIN (Consumes Form Data)
        // ----------------------------------------------------------------
        /// <summary>
        /// Specific endpoint for Swagger UI OAuth2 Password Flow.
        /// Consumes application/x-www-form-urlencoded.
        /// </summary>
        [HttpPost("SwaggerLogin")]
        [Consumes("application/x-www-form-urlencoded")]
        [AllowAnonymous]
        [ApiExplorerSettings(IgnoreApi = true)] // Optional: Hides this from the Swagger list itself to keep it clean, but the button still works
        public async Task<IActionResult> SwaggerLogin([FromForm] string username, [FromForm] string password)
        {
            
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == username);

            if (user == null || !_passwordService.VerifyPassword(password, user.PasswordHash))
            {
                return Unauthorized(new { error = "invalid_grant", error_description = "Invalid email or password" });
            }

            var accessToken = _tokenService.GenerateAccessToken(user);
            
            return Ok(new
            {
                access_token = accessToken,
                token_type = "Bearer",
                expires_in = int.Parse(Environment.GetEnvironmentVariable("JWT_EXPIRE_MINUTES") ?? "60") * 60
            });
        }

        // === REPORT COMMENT START ===
        // POST: api/Auth/RegisterPatient
        // DESCRIPTION: Registers a new patient user in the system.
        // EXPECTED_OUTCOME: Successful status code (201).
        // TEST_FILE: Controllers/AuthController.cs
        // === REPORT COMMENT END ===
        [HttpPost("RegisterPatient")]
        [AllowAnonymous]
        [Consumes("application/json")]
        [Produces("application/json")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegisterPatient(PatientRegisterRequest req)
        {
            if (await _db.Users.AnyAsync(u => u.Email == req.Email))
                return Conflict(new { message = "Email already registered" });

            if (string.IsNullOrWhiteSpace(req.Email) ||
                string.IsNullOrWhiteSpace(req.FirstName) ||
                string.IsNullOrWhiteSpace(req.LastName) ||
                string.IsNullOrWhiteSpace(req.Street) ||
                string.IsNullOrWhiteSpace(req.HouseNumber) ||
                string.IsNullOrWhiteSpace(req.City) ||
                string.IsNullOrWhiteSpace(req.ZipCode) ||
                req.DateOfBirth == default ||
                string.IsNullOrWhiteSpace(req.PhoneNumber) ||
                string.IsNullOrWhiteSpace(req.Password))
            {
                return BadRequest(new { message = "Alle verplichte velden moeten ingevuld worden." });
            }

            if (req.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
                return BadRequest(new { message = "Geboortedatum mag niet in de toekomst liggen." });

            if (req.DateOfBirth.Year < 1900)
                return BadRequest(new { message = "Gebortejaar moet later zijn dan 1900." });

            if (!EmailRegex().IsMatch(req.Email))
                return BadRequest(new { message = "Ongeldig email formaat." });

            if (!PhoneRegex().IsMatch(req.PhoneNumber))
                return BadRequest(new { message = "Telefoonnummer mag alleen maar cijfers, ' ', '-', en plus-tekens (+) bevatten." });

            if (req.PhoneNumber.Length > 20)
                return BadRequest(new { message = "Telefoonnummer moet minder dan 21 karakters bevatten." });

            var gp = await _db.GeneralPractitioners.FindAsync(req.GeneralPractitionerId);
            if (gp == null)
                return BadRequest(new { message = "Huisarts bestaat niet." });

            var insurance = await _db.InsuranceCompanies.FindAsync(req.InsuranceCompanyId);
            if (insurance == null)
                return BadRequest(new { message = "Zorgverzekering bestaat niet." });

            var strategy = _db.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var user = new User
                    {
                        Email = req.Email,
                        FirstName = req.FirstName,
                        Infix = string.IsNullOrWhiteSpace(req.Infix) ? null : req.Infix,
                        LastName = req.LastName,
                        Street = req.Street,
                        HouseNumber = req.HouseNumber,
                        City = req.City,
                        ZipCode = req.ZipCode,
                        DateOfBirth = req.DateOfBirth,
                        PhoneNumber = req.PhoneNumber,
                        PasswordHash = _passwordService.HashPassword(req.Password),
                        Role = "Patient"
                    };

                    _db.Users.Add(user);
                    await _db.SaveChangesAsync();

                    var patient = new Patient
                    {
                        UserId = user.UserId,
                        GeneralPractitionerId = req.GeneralPractitionerId,
                        InsuranceCompanyId = req.InsuranceCompanyId
                    };

                    _db.Patients.Add(patient);
                    await _db.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return CreatedAtAction(nameof(RegisterPatient), new { id = patient.PatientId }, patient);
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
        }

         // === REPORT COMMENT START ===
        // POST: api/Auth/login
        // DESCRIPTION: Checks login details of user.
        // EXPECTED_OUTCOME: Successful status code (200) with a new TokenResponse.
        // TEST_FILE: Controllers/AuthController.cs
        // === REPORT COMMENT END ===
        [HttpPost("login")]
        [AllowAnonymous]
        [Produces("application/json")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login(LoginRequest req)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
            if (user == null) return Unauthorized(new { message = "Deze combinatie van email en wachtwoord is niet bij ons bekend." });

            if (!_passwordService.VerifyPassword(req.Password, user.PasswordHash))
                return Unauthorized(new { message = "Deze combinatie van email en wachtwoord is niet bij ons bekend." });

            var accessToken = _tokenService.GenerateAccessToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();
            var refreshExpiry = _tokenService.GetRefreshTokenExpiry();

            await _tokenService.SaveRefreshTokenAsync(user, refreshToken, refreshExpiry);

            var resp = new TokenResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddMinutes(int.Parse(Environment.GetEnvironmentVariable("JWT_EXPIRE_MINUTES") ?? "60"))
            };

            return Ok(resp);
        }

        // === REPORT COMMENT START ===
        // POST: api/Auth/refresh
        // DESCRIPTION: Refreshes AccessToken of a user using the RefreshToken.
        // EXPECTED_OUTCOME: Successful status code (200) with a new TokenResponse.
        // TEST_FILE: Controllers/AuthController.cs
        // === REPORT COMMENT END ===
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(RefreshRequest req)
        {
            if (string.IsNullOrEmpty(req.RefreshToken)) return BadRequest();

            var existing = await _tokenService.GetRefreshTokenAsync(req.RefreshToken);
            if (existing?.ExpiresAt == null || existing.ExpiresAt < DateTime.UtcNow)
            {
                if (existing != null)
                    await _tokenService.RevokeRefreshTokenAsync(existing);

                return Unauthorized(new { message = "Refresh token is niet valide of is verlopen" });
            }

            var user = existing.User ?? await _db.Users.FindAsync(existing.UserId);
            if (user == null) return Unauthorized();

            await _tokenService.RevokeRefreshTokenAsync(existing);

            var newRefresh = _tokenService.GenerateRefreshToken();
            var refreshExpiry = _tokenService.GetRefreshTokenExpiry();
            await _tokenService.SaveRefreshTokenAsync(user, newRefresh, refreshExpiry);

            var newAccess = _tokenService.GenerateAccessToken(user);

            return Ok(new TokenResponse
            {
                AccessToken = newAccess,
                RefreshToken = newRefresh,
                ExpiresAt = DateTime.UtcNow.AddMinutes(int.Parse(Environment.GetEnvironmentVariable("JWT_EXPIRE_MINUTES") ?? "60"))
            });
        }

        // === REPORT COMMENT START ===
        // POST: api/Auth/logout
        // DESCRIPTION: Logs user out by removing the refresh token.
        // EXPECTED_OUTCOME: Successful status code (204).
        // TEST_FILE: Controllers/AuthController.cs
        // === REPORT COMMENT END ===
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshRequest req)
        {
            if (string.IsNullOrEmpty(req.RefreshToken)) return BadRequest();

            var existing = await _tokenService.GetRefreshTokenAsync(req.RefreshToken);
            if (existing != null)
            {
                await _tokenService.RevokeRefreshTokenAsync(existing);
            }

            return NoContent();
        }

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
        private static partial Regex EmailRegex();

        [GeneratedRegex(@"^\+?[\d\ \-]*$")]
        private static partial Regex PhoneRegex();
    }
}