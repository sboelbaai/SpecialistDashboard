using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppointmentController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<PatientController> _logger;

    public AppointmentController(AppDbContext context, ILogger<PatientController> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    // === REPORT COMMENT START ===
    // GET: api/Appointment/specialists-for-treatment
    // TEST_CASE: DZH-18-TC1
    // DESCRIPTION: Retrieves all specialists that can perform a certain treatment.
    // EXPECTED_OUTCOME:
    // - 200 OK: List of specialists that can perform the treatment
    // - 204 No Content: No specialists available
    // - 401 Unauthorized: Authentication required
    // - 500 Internal Server Error: Unexpected server error
    // TEST_FILE: Controllers/AppointmentController.cs
    [HttpGet("specialists-for-treatment", Name = "GetSpecialistsForTreatment")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetSpecialistsForTreatment([FromQuery] int treatmentId)
    {
        try
        {
            // Query to retrieve specialists for the given treatment
            var specialists = await _context.SpecialistTreatments
                .Where(st => st.TreatmentId == treatmentId)
                .Include(st => st.Specialist)
                .ThenInclude(s => s!.User)
                .Select(st => new
                {
                    specialistId = st.SpecialistId,
                    name = (st.Specialist!.User!.FirstName +
                            (string.IsNullOrEmpty(st.Specialist.User.Infix)
                                ? " "
                                : " " + st.Specialist.User.Infix + " ") +
                            st.Specialist.User.LastName).Trim()
                })
                .ToListAsync();

            if (specialists.Count == 0)
            {
                return NoContent(); // 204 when no specialists are found
            }

            return Ok(specialists); // 200 with specialist data
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving specialists.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
    
    // === REPORT COMMENT START ===
    // POST: api/Appointment/create
    // TEST_CASE: DZH-18-TC3
    // DESCRIPTION: Creates a new appointment.
    // EXPECTED_OUTCOME:
    // - 201 Created: Appointment successfully created
    // - 400 Bad Request: Invalid appointment data
    // - 401 Unauthorized: Authentication required
    // - 500 Internal Server Error: Unexpected server error
    // TEST_FILE: Controllers/AppointmentController.cs
    [HttpPost("create", Name = "create")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> Create([FromBody] CreateAppointmentRequest appointmentRequest)
    {
        try
        {
            // Validate SpecialistId
            var specialistExists = await _context.Specialists.AnyAsync(s => s.SpecialistId == appointmentRequest.SpecialistId);
            if (!specialistExists)
            {
                return BadRequest("Invalid SpecialistId.");
            }

            // Validate PatientId
            var patient = await _context.Patients.FindAsync(appointmentRequest.PatientId);
            if (patient == null)
            {
                return BadRequest("Invalid PatientId.");
            }

            // Validate TreatmentId
            var treatment = await _context.Treatments.FindAsync(appointmentRequest.TreatmentId);
            if (treatment == null)
            {
                return BadRequest("Invalid TreatmentId.");
            }
            
            // Validate ReferralId
            var referral = await _context.Referrals.FindAsync(appointmentRequest.ReferralId);
            if (referral == null)
            {
                return BadRequest("Invalid TreatmentId.");
            }

            // Check for overlapping appointments
            var appointmentEnd = appointmentRequest.ScheduledAt.AddMinutes(treatment.DurationInMinutes);
            
            if (appointmentEnd.Hour > 17 || (appointmentEnd.Hour == 17 && appointmentEnd.Minute > 0) ||
                appointmentRequest.ScheduledAt.Hour < 9)
            {
                return BadRequest("Afspraak moet binnen kantooruren (09:00 - 17:00) vallen.");
            }
            
            var hasOverlap = await _context.Appointments.AnyAsync(a =>
                a.SpecialistId == appointmentRequest.SpecialistId &&
                a.Status != "Cancelled" &&
                a.ScheduledAt < appointmentEnd &&
                a.ScheduledAt.AddMinutes(a.Treatment.DurationInMinutes) > appointmentRequest.ScheduledAt);

            if (hasOverlap)
            {
                return BadRequest("De afspraak overlapt met een andere afspraak van de specialist. Kies een andere tijd.");
            }
            
            // Create the appointment
            var appointment = new Appointment
            {
                SpecialistId = appointmentRequest.SpecialistId,
                PatientId = appointmentRequest.PatientId,
                TreatmentId = appointmentRequest.TreatmentId,
                ReferralId = appointmentRequest.ReferralId,
                ScheduledAt = appointmentRequest.ScheduledAt,
                InsuranceCompanyId = patient.InsuranceCompanyId,
                Status = "Scheduled",
            };
            
            referral.UsedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return Created();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating the appointment.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}