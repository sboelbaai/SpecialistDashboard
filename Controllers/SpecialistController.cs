using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using System.Security.Claims;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Specialist")]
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

    // === REPORT COMMENT START ===
    // GET: api/Specialist/appointments
    // TEST_CASE: DZH-30-TC1, DZH-105-TC1 ,DZH-105-TC2, DZH-105-TC3 , DZH-105-TC4, DZH-105-TC5, DZH-105-TC6, DZH-105-TC7, DZH-105-TC8, DZH-105-TC9, DZH-105-TC10, DZH-105-TC11, DZH-105-TC12, DZH-105-TC13, DZH-105-TC14 , DZH-105-TC15
    // DESCRIPTION: Retrieves all appointments for the current specialist.
    // EXPECTED_OUTCOME: - 200 OK: List of appointments for this specialist - 204 No Content: No appointments found - 403 Forbidden: Authenticated user not linked to a specialist record - 401 Unauthorized: Missing or invalid token
    // TEST_FILE: Controllers/SpecialistController.cs
    // === REPORT COMMENT END ===
    [HttpGet("appointments", Name = "GetSpecialistAppointments")]
    public async Task<ActionResult> GetSpecialistAppointments()
    {
        var specialistId = await GetSpecialistIdFromClaims();
        if (specialistId == null) return Forbid();

        var appointments = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p!.User)
            .Include(a => a.Patient).ThenInclude(p => p!.InsuranceCompany)
            .Include(a => a.Specialist).ThenInclude(s => s!.User)
            .Include(a => a.Treatment)
            .Where(a => a.SpecialistId == specialistId)
            .OrderBy(a => a.ScheduledAt)
            .Select(a => new
            {
                appointmentId = a.AppointmentId,
                scheduledAt = a.ScheduledAt,
                status = a.Status,
                results = a.Results,
                patient = new
                {
                    patientId = a.Patient!.PatientId,
                    user = new
                    {
                        firstName = a.Patient.User!.FirstName ?? "",
                        infix = a.Patient.User.Infix,
                        lastName = a.Patient.User.LastName ?? "",
                        name = $"{a.Patient.User.FirstName} {a.Patient.User.Infix} {a.Patient.User.LastName}".Replace("  ", " ").Trim()
                    },
                    insuranceCompany = new
                    {
                        name = a.Patient.InsuranceCompany != null ? a.Patient.InsuranceCompany.Name : null
                    }
                },
                treatment = new
                {
                    treatmentId = a.Treatment!.TreatmentId,
                    name = a.Treatment.Name
                }
            })
            .ToListAsync();

        if (appointments.Count == 0) return NoContent();
        return Ok(appointments);
    }

    // === REPORT COMMENT START ===
    // GET: api/Specialist/appointments/{id}
    // TEST_CASE: DZH-17-TC1 ,DZH-17-TC2, DZH-17-TC3
    // DESCRIPTION: Retrieves detailed information about a specific appointment, including patient, insurance company, specialist, referral, treatment, and health record (if accessible).
    // EXPECTED_OUTCOME: - 200 OK: Full appointment details - 404 Not Found: Appointment does not exist - 403 Forbidden: Appointment belongs to another specialist or user not linked to specialist record - 401 Unauthorized: Missing or invalid token
    // TEST_FILE: Controllers/SpecialistController.cs
    // === REPORT COMMENT END ===
    [HttpGet("appointments/{id}", Name = "GetSpecialistAppointmentById")]
    public async Task<ActionResult> GetSpecialistAppointmentById(int id)
    {
        var specialistId = await GetSpecialistIdFromClaims();
        if (specialistId == null) return Forbid();

        var appointment = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p!.User)
            .Include(a => a.Patient).ThenInclude(p => p!.InsuranceCompany)
            .Include(a => a.Patient).ThenInclude(p => p!.GeneralPractitioner).ThenInclude(gp => gp!.User)
            .Include(a => a.Specialist).ThenInclude(s => s!.User)
            .Include(a => a.Treatment)
            .Where(a => a.AppointmentId == id && a.SpecialistId == specialistId)
            .FirstOrDefaultAsync();

        if (appointment == null) return NotFound();

        // Check if specialist has access to health record
        var hasHealthRecordAccess = await _context.HealthRecords
            .AnyAsync(hr => hr.PatientId == appointment.PatientId 
                         && hr.SpecialistId == specialistId 
                         && hr.PermissionGivenAt != null);

        var healthRecord = hasHealthRecordAccess
            ? await _context.HealthRecords
                .Where(hr => hr.PatientId == appointment.PatientId && hr.SpecialistId == specialistId)
                .Select(hr => new
                {
                    healthRecordId = hr.HealthRecordId,
                    content = hr.Content,
                    permissionGivenAt = hr.PermissionGivenAt
                })
                .FirstOrDefaultAsync()
            : null;

        var result = new
        {
            appointmentId = appointment.AppointmentId,
            scheduledAt = appointment.ScheduledAt,
            status = appointment.Status,
            results = appointment.Results,
            patient = new
            {
                patientId = appointment.Patient!.PatientId,
                user = new
                {
                    firstName = appointment.Patient.User!.FirstName ?? "",
                    infix = appointment.Patient.User.Infix,
                    lastName = appointment.Patient.User.LastName ?? "",
                    name = $"{appointment.Patient.User.FirstName} {appointment.Patient.User.Infix} {appointment.Patient.User.LastName}".Replace("  ", " ").Trim()
                },
                insuranceCompany = appointment.Patient.InsuranceCompany != null ? new
                {
                    insuranceCompanyId = appointment.Patient.InsuranceCompany.InsuranceCompanyId,
                    name = appointment.Patient.InsuranceCompany.Name
                } : null,
                generalPractitioner = appointment.Patient.GeneralPractitioner != null ? new
                {
                    generalPractitionerId = appointment.Patient.GeneralPractitioner.GeneralPractitionerId,
                    user = new
                    {
                        firstName = appointment.Patient.GeneralPractitioner.User!.FirstName ?? "",
                        infix = appointment.Patient.GeneralPractitioner.User.Infix,
                        lastName = appointment.Patient.GeneralPractitioner.User.LastName ?? "",
                        name = $"{appointment.Patient.GeneralPractitioner.User.FirstName} {appointment.Patient.GeneralPractitioner.User.Infix} {appointment.Patient.GeneralPractitioner.User.LastName}".Replace("  ", " ").Trim()
                    }
                } : null
            },
            specialist = appointment.Specialist != null ? new
            {
                specialistId = appointment.Specialist.SpecialistId,
                user = new
                {
                    firstName = appointment.Specialist.User!.FirstName ?? "",
                    infix = appointment.Specialist.User.Infix,
                    lastName = appointment.Specialist.User.LastName ?? "",
                    name = $"{appointment.Specialist.User.FirstName} {appointment.Specialist.User.Infix} {appointment.Specialist.User.LastName}".Replace("  ", " ").Trim()
                }
            } : null,
            treatment = appointment.Treatment != null ? new
            {
                treatmentId = appointment.Treatment.TreatmentId,
                name = appointment.Treatment.Name,
                description = appointment.Treatment.Description
            } : null,
            healthRecord = healthRecord
        };

        return Ok(result);
    }

    private async Task<int?> GetSpecialistIdFromClaims()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId)) return null;
        
        var specialist = await _context.Specialists.FirstOrDefaultAsync(s => s.UserId == userId);
        return specialist?.SpecialistId;
    }
}