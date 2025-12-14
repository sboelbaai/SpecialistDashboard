using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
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
    public async Task<ActionResult> GetAppointments([FromQuery] int limit = 0)
    {
        try
        {
            // Retrieve all appointments for the current patient
            var query = _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Specialist)
                    .ThenInclude(s => s.User)
                .Include(a => a.Treatment)
                .Select(a => new
                {
                    appointmentId = a.AppointmentId,
                    date = a.ScheduledAt,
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
                            name = (a.Specialist.User.FirstName + (string.IsNullOrEmpty(a.Specialist.User.Infix) ? " " : " " + a.Specialist.User.Infix + " ") + a.Specialist.User.LastName).Trim()
                        }
                    },
                    treatment = new
                    {
                        name = a.Treatment.Name,
                        description = a.Treatment.Description
                    }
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
            _logger.LogError(ex, "An error occurred while retrieving appointments.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}