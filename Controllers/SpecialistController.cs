using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SpecialistController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<PatientController> _logger;

    public SpecialistController(AppDbContext context, ILogger<PatientController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    // === REPORT COMMENT START ===
    // GET: api/Specialist/appointments-in-range
    // TEST_CASE: DZH-18-TC2
    // DESCRIPTION: Retrieves all appointments of a specialist for a given range.
    // EXPECTED_OUTCOME:
    // - 200 OK: List of appointments
    // - 204 No Content: No appointments available
    // - 401 Unauthorized: Authentication required
    // - 500 Internal Server Error: Unexpected server error
    // TEST_FILE: Controllers/SpecialistController.cs
    [HttpGet("appointments-in-range", Name = "GetAppointmentsForSpecialistInRange")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetAppointmentsForSpecialistInRange([FromQuery] int specialistId, [FromQuery] DateTime start, [FromQuery] DateTime end)
    {
        try
        {
            // Query to retrieve appointments for the specialist in the specified date range
            var appointments = await _context.Appointments
                .Where(a => a.SpecialistId == specialistId &&
                            a.ScheduledAt >= start &&
                            a.ScheduledAt < end)
                .Where(a => a.Status != "Cancelled")
                .Include(a => a.Treatment)
                .Select(a => new
                {
                    appointmentId = a.AppointmentId,
                    status = a.Status,
                    scheduledAt = a.ScheduledAt,
                    treatment = new
                    {
                        durationInMinutes = a.Treatment.DurationInMinutes,
                    }
                })
                .ToListAsync();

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
}