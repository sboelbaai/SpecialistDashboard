using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<PatientController> _logger;

    public PatientController(AppDbContext context, ILogger<PatientController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    // === REPORT COMMENT START ===
    // GET: api/Patient/appointments
    // TEST_CASE: DZH-16-TC1
    // DESCRIPTION: Retrieves all appointments up to optional limit and optionally only future ones.
    // EXPECTED_OUTCOME:
    // - 200 OK: List of appointments
    // - 204 No Content: No appointments available
    // - 401 Unauthorized: Invalid user token
    // - 500 Internal Server Error: Unexpected server error
    // TEST_FILE: Controllers/PatientController.cs
    [HttpGet("appointments", Name = "GetAppointments")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetAppointments([FromQuery] int limit = 0, [FromQuery] bool onlyUpcoming = false)
    {
        // Extract userId from the access token
        var patient = await GetPatientFromClaims();
        if (patient == null)
        {
            return Unauthorized("Invalid user token.");
        }

        try
        {
            // Retrieve all appointments for the current patient
            var query = _context.Appointments
                .Include(a => a.Patient)
                .ThenInclude(p => p.User)
                .Include(a => a.Specialist)
                .ThenInclude(s => s.User)
                .Include(a => a.Treatment)
                .Where(a => a.PatientId == patient.PatientId)
                .OrderBy(a => a.ScheduledAt)
                .Select(a => new
                {
                    appointmentId = a.AppointmentId,
                    scheduledAt = a.ScheduledAt,
                    status = a.Status,
                    results = a.Results,
                    patient = new
                    {
                        user = new
                        {
                            name = (a.Patient.User.FirstName +
                                    (string.IsNullOrEmpty(a.Patient.User.Infix)
                                        ? " "
                                        : " " + a.Patient.User.Infix + " ") + a.Patient.User.LastName).Trim()
                        }
                    },
                    specialist = new
                    {
                        user = new
                        {
                            name = (a.Specialist.User!.FirstName +
                                    (string.IsNullOrEmpty(a.Specialist.User.Infix)
                                        ? " "
                                        : " " + a.Specialist.User.Infix + " ") + a.Specialist.User.LastName).Trim()
                        }
                    },
                    treatment = new
                    {
                        name = a.Treatment.Name,
                        description = a.Treatment.Description
                    }
                });

            // Apply the onlyUpcoming filter if specified
            if (onlyUpcoming)
            {
                query = query.Where(a => a.status != "Completed" && a.status != "Canceled");
            }

            var appointments = limit > 0
                ? await query.Take(limit).ToListAsync()
                : await query.ToListAsync();

            if (appointments.Count == 0)
            {
                return NoContent(); // 204 when no appointments are found
            }
            
            return Ok(appointments); // 200 with appointment data
        }

        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving appointments.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                "An error occurred while processing your request.");
        }
    }
    
    // === REPORT COMMENT START ===
    // GET: api/Patient/appointment-results
    // TEST_CASE: DZH-16-TC2
    // DESCRIPTION: Retrieves all appointment results up to an optional limit.
    // EXPECTED_OUTCOME:
    // - 200 OK: List of appointment results
    // - 204 No Content: No results available
    // - 401 Unauthorized: Invalid user token
    // - 500 Internal Server Error: Unexpected server error
    // TEST_FILE: Controllers/PatientController.cs
    [HttpGet("appointment-results", Name = "GetAppointmentResults")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetAppointmentResults([FromQuery] int limit = 0)
    {
        // Extract userId from the access token
        var patient = await GetPatientFromClaims();
        if (patient == null)
        {
            return Unauthorized("Invalid user token.");
        }
        
        try
        {
            // Retrieve all appointments for the current patient
            var query = _context.Appointments
                .OrderBy(a => a.ScheduledAt)
                .Where(a => a.Results != null && a.Results != "")
                .Where(a => a.PatientId == patient.PatientId)
                .Select(a => new
                {
                    appointmentId = a.AppointmentId,
                    results = a.Results
            });
            
            var appointments = limit > 0 
                ? await query.Take(limit).ToListAsync() 
                : await query.ToListAsync();
            
            if (appointments.Count == 0)
            {
                return NoContent(); // 204 when no appointments are found
            }
            
            return Ok(appointments); // 200 with appointment data
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving appointment results.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
    
    // === REPORT COMMENT START ===
    // GET: api/Patient/notifications
    // TEST_CASE: DZH-16-TC3
    // DESCRIPTION: Retrieves all notifications for the patient up to an optional limit.
    // EXPECTED_OUTCOME:
    // - 200 OK: List of notifications
    // - 204 No Content: No notifications available
    // - 401 Unauthorized: Invalid user token
    // - 500 Internal Server Error: Unexpected server error
    // TEST_FILE: Controllers/PatientController.cs
    [HttpGet("notifications", Name = "GetNotifications")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetNotifications([FromQuery] int limit = 0)
    {        
        // Extract userId from the access token
        var patient = await GetPatientFromClaims();
        if (patient == null)
        {
            return Unauthorized("Invalid user token.");
        }
        
        try
        {
            // Retrieve all appointments for the current patient
            var query = _context.Notifications
                .OrderByDescending(a => a.CreatedAt)
                .Where(a => a.UserId == patient.UserId)
                .Select(a => new
                {
                    notificationId = a.NotificationId,
                    title = a.Title,
                    message = a.Message,
                    type = a.Type,
                    createdAt = a.CreatedAt,
                    isRead = a.ReadAt
                });

            var notifications = limit > 0 
                ? await query.Take(limit).ToListAsync() 
                : await query.ToListAsync();

            if (notifications.Count == 0)
            {
                return NoContent(); // 204 when no notifications are found
            }

            return Ok(notifications); // 200 with notification data
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving notifications.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
    
    // === REPORT COMMENT START ===
    // GET: api/Patient/referrals
    // TEST_CASE: DZH-18-TC1
    // DESCRIPTION: Retrieves all referrals for the patient.
    // EXPECTED_OUTCOME:
    // - 200 OK: List of referrals
    // - 204 No Content: No referrals available
    // - 500 Internal Server Error: Unexpected server error
    // TEST_FILE: Controllers/PatientController.cs
    [HttpGet("referrals", Name = "GetReferrals")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetReferrals()
    {
        // Extract userId from the access token
        var patient = await GetPatientFromClaims();
        if (patient == null)
        {
            return Unauthorized("Invalid user token.");
        }

        try
        {
            // Retrieve all referrals for the current patient
            var referrals = await _context.Referrals
                .Include(r => r.GeneralPractitioner)
                .ThenInclude(gp => gp.User)
                .Include(r => r.Treatment)
                .Where(r => r.PatientId == patient.PatientId)
                .Where(r => r.UsedDate == null)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    referralId = r.ReferralId,
                    patientId = r.PatientId,
                    referredBy = new
                    {
                        user = new
                        {
                            name = (r.GeneralPractitioner.User.FirstName +
                                    (string.IsNullOrEmpty(r.GeneralPractitioner.User.Infix)
                                        ? " "
                                        : " " + r.GeneralPractitioner.User.Infix + " ") + r.GeneralPractitioner.User.LastName).Trim()
                        }
                    },
                    createdAt = r.CreatedAt,
                    treatment = new
                    {
                        treatmentId =  r.Treatment.TreatmentId,
                        name = r.Treatment.Name,
                        durationInMinutes = r.Treatment.DurationInMinutes
                    }
                }).ToListAsync();

            if (referrals.Count == 0)
            {
                return NoContent(); // 204 when no referrals are found
            }

            return Ok(referrals); // 200 with referral data
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving referrals.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
    
    
    private async Task<Patient?> GetPatientFromClaims()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            return null;
        }

        var patientForUser = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
        return patientForUser;
    }
}
