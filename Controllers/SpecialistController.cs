using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SpecialistController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<SpecialistController> _logger;

    public SpecialistController(AppDbContext context, ILogger<SpecialistController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    // === REPORT COMMENT START ===
    // GET: api/GeneralPractitioner/treatments
    // TEST_CASE: DZH-30-TC2
    // DESCRIPTION: Retrieves all treatments (id + name) for selection.
    // EXPECTED_OUTCOME:
    //   - 200 OK: List of treatments
    //   - 204 No Content: No treatments available
    // TEST_FILE: Controllers/SpecialistController.cs
    // === REPORT COMMENT END ===
    [HttpGet("appointments")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetUpcomingAppointments()
    {
        var appointments = await _context.Appointments
            .Include(a => a.Patient)
                .ThenInclude(p => p.User)
            .Where(a => a.ScheduledAt >= DateTime.UtcNow)
            .OrderBy(a => a.ScheduledAt)
            .Take(5)
            .Select(a => new
            {
                appointmentId = a.AppointmentId,
                scheduledAt = a.ScheduledAt,
                patientName =
                    a.Patient.User.FirstName + " " +
                    (string.IsNullOrEmpty(a.Patient.User.Infix) ? "" : a.Patient.User.Infix + " ") +
                    a.Patient.User.LastName
            })
            .ToListAsync();

        if (appointments.Count == 0)
        {
            _logger.LogInformation("No upcoming appointments found.");
            return NoContent();
        }

        _logger.LogInformation("Fetched {Count} upcoming appointments.", appointments.Count);
        return Ok(appointments);
    }

    // === REPORT COMMENT START ===
    // GET: api/GeneralPractitioner/treatments
    // TEST_CASE: DZH-30-TC2
    // DESCRIPTION: Retrieves all treatments (id + name) for selection.
    // EXPECTED_OUTCOME:
    //   - 200 OK: List of treatments
    //   - 204 No Content: No treatments available
    // TEST_FILE: Controllers/SpecialistController.cs
    // === REPORT COMMENT END ===
    [HttpGet("notifications")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetRecentNotifications()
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
        {
            _logger.LogInformation("No recent notifications found.");
            return NoContent();
        }

        _logger.LogInformation("Fetched {Count} recent notifications.", notifications.Count);
        return Ok(notifications);
    }
}
