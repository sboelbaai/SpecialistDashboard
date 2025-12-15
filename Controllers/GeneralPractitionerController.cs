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
            .Take(5)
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
            .Take(5)
            .ToListAsync();

        if (recentCompleted.Count == 0)
        {
            return NoContent(); // 204 when no completed research found
        }

        return Ok(recentCompleted); // 200 with data
    }

    [HttpGet("patients", Name = "GetGpPatients")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetGpPatients([FromQuery] int? generalPractitionerId = null)
    {
        // Require GP id
        if (!generalPractitionerId.HasValue)
        {
            return Unauthorized(new { message = "generalPractitionerId is required" });
        }

        // Validate GP id
        var gpExists = await _context.GeneralPractitioners
            .AnyAsync(gp => gp.GeneralPractitionerId == generalPractitionerId.Value);
        if (!gpExists)
        {
            return NotFound(new { message = $"General Practitioner with id {generalPractitionerId.Value} not found." });
        }

        var patients = await _context.Patients
            .Include(p => p.User)
            .Where(p => p.GeneralPractitionerId == generalPractitionerId.Value)
            .Select(p => new
            {
                patientId = p.PatientId,
                name = (p.User.FirstName + (string.IsNullOrEmpty(p.User.Infix) ? " " : " " + p.User.Infix + " ") + p.User.LastName).Trim()
            })
            .OrderBy(p => p.name)
            .ToListAsync();

        if (patients.Count == 0)
        {
            return NoContent();
        }

        return Ok(patients);
    }

    [HttpGet("treatments", Name = "GetTreatments")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> GetTreatments()
    {
        var treatments = await _context.Treatments
            .Select(t => new { treatmentId = t.TreatmentId, name = t.Name })
            .OrderBy(t => t.name)
            .ToListAsync();

        if (treatments.Count == 0)
        {
            return NoContent();
        }

        return Ok(treatments);
    }

    public class CreateReferralRequest
    {
        public int GeneralPractitionerId { get; set; }
        public int PatientId { get; set; }
        public int TreatmentId { get; set; }
    }

    [HttpPost("referrals", Name = "CreateReferral")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> CreateReferral([FromBody] CreateReferralRequest request)
    {
        if (request.GeneralPractitionerId <= 0 || request.PatientId <= 0 || request.TreatmentId <= 0)
        {
            return BadRequest(new { message = "generalPractitionerId, patientId en treatmentId zijn verplicht" });
        }

        var gpExists = await _context.GeneralPractitioners.AnyAsync(gp => gp.GeneralPractitionerId == request.GeneralPractitionerId);
        if (!gpExists)
        {
            return NotFound(new { message = $"General Practitioner with id {request.GeneralPractitionerId} not found." });
        }

        var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientId == request.PatientId && p.GeneralPractitionerId == request.GeneralPractitionerId);
        if (patient == null)
        {
            return NotFound(new { message = $"Patient {request.PatientId} niet gekoppeld aan huisarts {request.GeneralPractitionerId}." });
        }

        var treatment = await _context.Treatments.FirstOrDefaultAsync(t => t.TreatmentId == request.TreatmentId);
        if (treatment == null)
        {
            return NotFound(new { message = $"Treatment {request.TreatmentId} niet gevonden." });
        }

        var referral = new Referral
        {
            GeneralPractitionerId = request.GeneralPractitionerId,
            PatientId = request.PatientId,
            TreatmentId = request.TreatmentId
        };

        _context.Referrals.Add(referral);
        await _context.SaveChangesAsync();

        return CreatedAtRoute("CreateReferral", new { id = referral.ReferralId }, new
        {
            referralId = referral.ReferralId,
            generalPractitionerId = referral.GeneralPractitionerId,
            patientId = referral.PatientId,
            treatmentId = referral.TreatmentId
        });
    }
}