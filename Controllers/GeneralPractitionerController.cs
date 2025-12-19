
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GeneralPractitionerController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<GeneralPractitionerController> _logger;

    public GeneralPractitionerController(AppDbContext context, ILogger<GeneralPractitionerController> logger)
    {
        _context = context;
        _logger = logger;
    }
    // GET: api/Auth/GeneralPractitioner
    // === REPORT COMMENT START ===
    // DESCRIPTION: Retrieves all general practitioners' names.
    // EXPECTED_OUTCOME: Successful status code (200).
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpGet]
    public async Task<IActionResult> GetGeneralPractitioners()
    {
        var practitioners = await _context.GeneralPractitioners
            .Include(gp => gp.User)
            .Select(gp => new
            { gp.GeneralPractitionerId, gp.User.FirstName, gp.User.Infix, gp.User.LastName })
            .ToListAsync();

        if (practitioners.Count < 1)
        {
            return NoContent();
        }
        
        return Ok(practitioners);
    }

    [HttpGet("recent-dossier-requests", Name = "GetRecentDossierRequests")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetRecentDossierRequests()
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves the 5 most recent health record access requests ordered by permission date.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Up to 5 HealthRecord objects including Patient, Specialist, and GeneralPractitioner details
        //   - 204 No Content: No recent dossier requests available
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/GeneralPractitionerController.cs
        // === REPORT COMMENT END ===
        
        var recentRequests = await _context.HealthRecords
            .Include(hr => hr.Patient)
                .ThenInclude(p => p.User)
            .Include(hr => hr.Specialist)
                .ThenInclude(s => s.User)
            .Include(hr => hr.GeneralPractitioner)
                .ThenInclude(gp => gp.User)
            .OrderByDescending(hr => hr.PermissionGivenAt)
            .Select(hr => new {
                healthRecordId = hr.HealthRecordId,
                content = hr.Content,
                permissionGivenAt = hr.PermissionGivenAt,
                patient = new {
                    user = new {
                        name = (hr.Patient.User.FirstName + (string.IsNullOrEmpty(hr.Patient.User.Infix) ? " " : " " + hr.Patient.User.Infix + " ") + hr.Patient.User.LastName).Trim()
                    }
                },
                specialist = new {
                    user = new {
                        name = (hr.Specialist.User.FirstName + (string.IsNullOrEmpty(hr.Specialist.User.Infix) ? " " : " " + hr.Specialist.User.Infix + " ") + hr.Specialist.User.LastName).Trim()
                    }
                },
                generalPractitioner = new {
                    user = new {
                        name = (hr.GeneralPractitioner.User.FirstName + (string.IsNullOrEmpty(hr.GeneralPractitioner.User.Infix) ? " " : " " + hr.GeneralPractitioner.User.Infix + " ") + hr.GeneralPractitioner.User.LastName).Trim()
                    }
                }
            })
            .ToListAsync();

        if (recentRequests.Count == 0)
        {
            return NoContent(); // 204 when no recent dossier requests
        }

        return Ok(recentRequests); // 200 with flattened data
    }

    [HttpGet("recent-completed-research", Name = "GetRecentCompletedResearch")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Appointment>))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<Appointment>>> GetRecentCompletedResearch([FromQuery] int? generalPractitionerId = null)
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves the 5 most recent completed research appointments (with results), filtered by General Practitioner.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Up to 5 Appointment records including Patient, Specialist, Treatment, and Results
        //   - 204 No Content: No completed research found for the given GP
        //   - 401 Unauthorized: Missing required generalPractitionerId
        //   - 404 Not Found: Provided generalPractitionerId does not exist
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/GeneralPractitionerController.cs
        // === REPORT COMMENT END ===
        // Require GP id, return 401 if missing
        if (!generalPractitionerId.HasValue)
        {
            return Unauthorized(new { message = "generalPractitionerId is required" });
        }

        // Validate GP id
        var gpExists = await _context.GeneralPractitioners
            .AnyAsync(gp => gp.GeneralPractitionerId == generalPractitionerId.Value);
        if (!gpExists)
        {
            return NotFound(new { message = $"General Practitioner with id {generalPractitionerId.Value} not found." }); // 404 when GP doesn't exist
        }

        var query = _context.Appointments
            .Include(a => a.Patient)
                .ThenInclude(p => p.User)
            .Include(a => a.Specialist)
                .ThenInclude(s => s.User)
            .Include(a => a.Treatment)
            .Where(a => a.Results != null || a.Status == "Completed");

        query = query.Where(a => a.Patient.GeneralPractitionerId == generalPractitionerId.Value);

        var recentCompleted = await query
            .OrderByDescending(a => a.ScheduledAt)
            .ToListAsync();

        if (recentCompleted.Count == 0)
        {
            return NoContent(); // 204 when no completed research found
        }

        return Ok(recentCompleted); // 200 with data
    }

    [HttpGet("approved-research-results", Name = "GetApprovedResearchResults")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetApprovedResearchResults()
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves research results where permission has been given (PermissionGivenAt is not null).
        // EXPECTED_OUTCOME:
        //   - 200 OK: List of Appointments with approved results
        //   - 204 No Content: No approved research results found
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/GeneralPractitionerController.cs
        // === REPORT COMMENT END ===
        
        var approvedResults = await _context.AppointmentResultPermissions
            .Where(arp => arp.PermissionGivenAt != null)
            .Include(arp => arp.Appointment)
                .ThenInclude(a => a.Patient)
                    .ThenInclude(p => p.User)
            .Include(arp => arp.Appointment)
                .ThenInclude(a => a.Specialist)
                    .ThenInclude(s => s.User)
            .Include(arp => arp.Appointment)
                .ThenInclude(a => a.Treatment)
            .Select(arp => new {
                appointmentId = arp.Appointment.AppointmentId,
                permissionGivenAt = arp.PermissionGivenAt,
                patient = new {
                    user = new {
                        name = (arp.Appointment.Patient.User.FirstName + (string.IsNullOrEmpty(arp.Appointment.Patient.User.Infix) ? " " : " " + arp.Appointment.Patient.User.Infix + " ") + arp.Appointment.Patient.User.LastName).Trim()
                    }
                },
                specialist = new {
                    user = new {
                        name = (arp.Appointment.Specialist.User.FirstName + (string.IsNullOrEmpty(arp.Appointment.Specialist.User.Infix) ? " " : " " + arp.Appointment.Specialist.User.Infix + " ") + arp.Appointment.Specialist.User.LastName).Trim()
                    }
                },
                treatment = new {
                    name = arp.Appointment.Treatment.Name
                },
                results = arp.Appointment.Results,
                scheduledAt = arp.Appointment.ScheduledAt
            })
            .OrderByDescending(a => a.scheduledAt)
            .ToListAsync();

        if (approvedResults.Count == 0)
        {
            return NoContent(); // 204 when no approved results
        }

        return Ok(approvedResults); // 200 with approved results
    }
    [HttpGet("dashboard-appointments")]
    public async Task<IActionResult> GetDashboardAppointments()
    {
        var appointments = await _context.Appointments
            .Include(a => a.Patient)
            .ThenInclude(p => p.User)
            .Where(a => a.ScheduledAt >= DateTime.Now)
            .OrderBy(a => a.ScheduledAt)
            .Take(5)
            .Select(a => new
            {
                appointmentId = a.AppointmentId,
                scheduledAt = a.ScheduledAt,
                patientName =
                    a.Patient.User.FirstName + " " +
                    (string.IsNullOrEmpty(a.Patient.User.Infix)
                        ? ""
                        : a.Patient.User.Infix + " ") +
                    a.Patient.User.LastName
            })
            .ToListAsync();

        if (appointments.Count == 0)
            return NoContent();

        return Ok(appointments);
    }

    [HttpGet("dashboard-notifications")]
    public async Task<IActionResult> GetDashboardNotifications()
    {
        var notifications = await _context.Notifications
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .Select(n => new
            {
                notificationId = n.NotificationId,
                title = n.Title,
                message = n.Message,
                createdAt = n.CreatedAt
            })
            .ToListAsync();

        if (notifications.Count == 0)
            return NoContent();

        return Ok(notifications);
    }

}