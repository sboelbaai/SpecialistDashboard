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

    [HttpGet("appointments", Name = "GetAppointments")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetAppointments([FromQuery] int limit = 0, [FromQuery] bool onlyUpcoming = false)
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves upcoming appointments ordered by scheduledAt to a limit set by the query parameter.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Up to [limit] appointment objects including Patient, Specialist, and Treatment details
        //   - 204 No Content: No appointments available
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/PatientController.cs
        // === REPORT COMMENT END ===
        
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
                        name = (a.Patient.User.FirstName + (string.IsNullOrEmpty(a.Patient.User.Infix) ? " " : " " + a.Patient.User.Infix + " ") + a.Patient.User.LastName).Trim()
                    }
                },
                specialist = new
                {
                    user = new
                    {
                        name = (a.Specialist.User!.FirstName + (string.IsNullOrEmpty(a.Specialist.User.Infix) ? " " : " " + a.Specialist.User.Infix + " ") + a.Specialist.User.LastName).Trim()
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
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
    
    
    [HttpGet("appointment-results", Name = "GetAppointmentResults")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetAppointments([FromQuery] int limit = 0)
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves upcoming appointments ordered by scheduledAt to a limit set by the query parameter.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Up to [limit] appointment results objects
        //   - 204 No Content: No appointments results available
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/PatientController.cs
        // === REPORT COMMENT END ===
                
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
    
    [HttpGet("notifications", Name = "GetNotifications")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetNotifications([FromQuery] int limit = 0)
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves notifications ordered descending by createdAt date to a limit set by the query parameter.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Up [limit] notification objects
        //   - 204 No Content: No recent notificaitons available
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/PatientController.cs
        // === REPORT COMMENT END ===
                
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
