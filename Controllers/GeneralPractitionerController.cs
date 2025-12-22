using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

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
    
    // === REPORT COMMENT START ===
    // GET: api/GeneralPractitioner
    // DESCRIPTION: Retrieves all general practitioners' names for selection lists.
    // EXPECTED_OUTCOME: 200 OK with list of GP IDs and names, or 204 No Content.
    // === REPORT COMMENT END ===
    [HttpGet]
    public async Task<IActionResult> GetGeneralPractitioners()
    {
        var practitioners = await _context.GeneralPractitioners
            .Include(gp => gp.User)
            .Select(gp => new
            { gp.GeneralPractitionerId, gp.User.FirstName, gp.User.Infix, gp.User.LastName })
            .ToListAsync();

        if (practitioners.Count < 1) return NoContent();
        return Ok(practitioners);
    }

    // === REPORT COMMENT START ===
    // GET: api/GeneralPractitioner/recent-dossier-requests
    // TEST_CASE: DZH-43-TC1.1, DZH-43-TC1.2, DZH-43-TC4
    // DESCRIPTION: Retrieves the 5 most recent health record access requests for the GP dashboard.
    // EXPECTED_OUTCOME: 200 OK with flattened names (Patient/Specialist), or 204 No Content.
    // === REPORT COMMENT END ===
    [Authorize]
    [HttpGet("recent-dossier-requests", Name = "GetRecentDossierRequests")]
    public async Task<ActionResult> GetRecentDossierRequests()
    {
        var generalPractitionerId = await GetGpIdFromClaims();
        if (generalPractitionerId == null) return Unauthorized();
        
        var recentRequests = await _context.HealthRecords
            .Include(hr => hr.Patient).ThenInclude(p => p.User)
            .Include(hr => hr.Specialist).ThenInclude(s => s.User)
            .Where(hr => hr.GeneralPractitionerId == generalPractitionerId)
            .Where(hr =>
                hr.Patient != null && hr.Patient.User != null &&
                hr.Specialist != null && hr.Specialist.User != null &&
                hr.GeneralPractitioner != null && hr.GeneralPractitioner.User != null)
            .OrderByDescending(hr => hr.PermissionGivenAt)
            .Take(5)
            .ToListAsync();
        
        var result = recentRequests.Select(hr => new {
            healthRecordId = hr.HealthRecordId,
            permissionGivenAt = hr.PermissionGivenAt,
            patient = new { user = new { name = $"{hr.Patient?.User?.FirstName} {hr.Patient?.User?.LastName}".Trim() } },
            specialist = new { user = new { name = $"{hr.Specialist?.User?.FirstName} {hr.Specialist?.User?.LastName}".Trim() } }
        }).ToList();

        if (result.Count == 0) return NoContent();
        return Ok(result);
    }

    // === REPORT COMMENT START ===
    // GET: api/GeneralPractitioner/recent-completed-research
    // TEST_CASE: DZH-43-TC2.1, DZH-43-TC2.2, DZH-43-TC2.5
    // DESCRIPTION: Retrieves completed research where permission is NOT yet granted to the GP.
    // EXPECTED_OUTCOME: 200 OK (List showing 'Request Access' button in UI), or 204 No Content.
    // === REPORT COMMENT END ===
    [Authorize]
    [HttpGet("recent-completed-research", Name = "GetRecentCompletedResearch")]
    public async Task<ActionResult<IEnumerable<Appointment>>> GetRecentCompletedResearch()
    {
        var generalPractitionerId = await GetGpIdFromClaims();
        if (generalPractitionerId == null) return Unauthorized();
        
        var recentCompleted = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Specialist).ThenInclude(s => s.User)
            .Include(a => a.Treatment)
            .Where(a => (a.Results != null || a.Status == "Completed") 
                     && a.Patient.GeneralPractitionerId == generalPractitionerId
                     && !_context.AppointmentResultPermissions.Any(arp => 
                         arp.AppointmentId == a.AppointmentId && arp.ReceiverId == generalPractitionerId))
            .OrderByDescending(a => a.ScheduledAt)
            .ToListAsync();

        if (recentCompleted.Count == 0) return NoContent();
        return Ok(recentCompleted);
    }

    // === REPORT COMMENT START ===
    // GET: api/GeneralPractitioner/approved-research-results
    // TEST_CASE: DZH-43-TC2.3, DZH-43-TC2.4, DZH-43-TC3
    // DESCRIPTION: Retrieves research results where GP ALREADY has permission.
    // EXPECTED_OUTCOME: 200 OK with results visible, or 204 No Content.
    // === REPORT COMMENT END ===
    [Authorize]
    [HttpGet("approved-research-results", Name = "GetApprovedResearchResults")]
    public async Task<ActionResult> GetApprovedResearchResults()
    {
        var generalPractitionerId = await GetGpIdFromClaims();
        if (generalPractitionerId == null) return Unauthorized();
        
        var approvedResults = await _context.AppointmentResultPermissions
            .Where(arp => arp.PermissionGivenAt != null && arp.ReceiverId == generalPractitionerId)
            .Include(arp => arp.Appointment!).ThenInclude(a => a.Patient!.User)
            .Include(arp => arp.Appointment!).ThenInclude(a => a.Specialist!.User)
            .Include(arp => arp.Appointment!).ThenInclude(a => a.Treatment)
            .Select(arp => new {
                appointmentId = arp.Appointment!.AppointmentId,
                permissionGivenAt = arp.PermissionGivenAt,
                patient = new { user = new { name = $"{arp.Appointment.Patient!.User!.FirstName} {arp.Appointment.Patient.User.LastName}" } },
                specialist = new { user = new { name = $"{arp.Appointment.Specialist!.User!.FirstName} {arp.Appointment.Specialist.User.LastName}" } },
                treatment = new { name = arp.Appointment.Treatment!.Name },
                results = arp.Appointment.Results
            })
            .ToListAsync();

        if (approvedResults.Count == 0) return NoContent();
        return Ok(approvedResults);
    }

    // === REPORT COMMENT START ===
    // TEST_CASE: DZH-19-TC1
    // DESCRIPTION: Retrieves all patients for a given GP (from query or token).
    // EXPECTED_OUTCOME:
    //   - 200 OK: List of patients (id + formatted name)
    //   - 204 No Content: No patients found for the GP
    //   - 401 Unauthorized: Missing/invalid GP identity
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [Authorize]
    [HttpGet("patients")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> GetPatients([FromQuery] int? generalPractitionerId)
    {
        var gpId = generalPractitionerId ?? await GetGpIdFromClaims();
        if (gpId == null)
        {
            return Unauthorized(new { message = "Missing or invalid user identity in access token" });
        }

        var patients = await _context.Patients
            .Include(p => p.User)
            .Where(p => p.GeneralPractitionerId == gpId)
            .Select(p => new
            {
                patientId = p.PatientId,
                name = (p.User.FirstName + (string.IsNullOrEmpty(p.User.Infix) ? " " : " " + p.User.Infix + " ") + p.User.LastName).Trim()
            })
            .ToListAsync();

        if (patients.Count == 0)
        {
            return NoContent();
        }

        return Ok(patients);
    }

    // === REPORT COMMENT START ===
    // TEST_CASE: DZH-19-TC2
    // DESCRIPTION: Retrieves all treatments (id + name) for selection.
    // EXPECTED_OUTCOME:
    //   - 200 OK: List of treatments
    //   - 204 No Content: No treatments available
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [Authorize]
    [HttpGet("treatments")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> GetTreatments()
    {
        var treatments = await _context.Treatments
            .Select(t => new { treatmentId = t.TreatmentId, name = t.Name })
            .ToListAsync();

        if (treatments.Count == 0)
        {
            return NoContent();
        }

        return Ok(treatments);
    }

    // === REPORT COMMENT START ===
    // TEST_CASE: DZH-19-TC3
    // DESCRIPTION: Creates a referral from a GP to a specialist for a patient.
    // EXPECTED_OUTCOME:
    //   - 200 OK: Referral created, returns referralId
    //   - 400 Bad Request: Patient not linked to GP or treatment invalid
    //   - 401 Unauthorized: Missing/invalid GP identity
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [Authorize]
    [HttpPost("referrals")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> CreateReferral([FromBody] Referral referral)
    {
        var gpId = referral.GeneralPractitionerId != 0 ? referral.GeneralPractitionerId : (int?)(await GetGpIdFromClaims());
        if (gpId == null)
        {
            return Unauthorized(new { message = "Missing or invalid user identity in access token" });
        }

        var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientId == referral.PatientId);
        if (patient == null || patient.GeneralPractitionerId != gpId)
        {
            return BadRequest(new { message = "Invalid patient for this general practitioner" });
        }

        var treatmentExists = await _context.Treatments.AnyAsync(t => t.TreatmentId == referral.TreatmentId);
        if (!treatmentExists)
        {
            return BadRequest(new { message = "Invalid treatment" });
        }

        referral.GeneralPractitionerId = gpId.Value;
        _context.Referrals.Add(referral);
        await _context.SaveChangesAsync();

        return Ok(new { referralId = referral.ReferralId });
    }

    // === REPORT COMMENT START ===
    // TEST_CASE: DZH-19-TC4
    // DESCRIPTION: Extracts GP id from the authenticated user's claims; returns null when missing/invalid.
    // EXPECTED_OUTCOME:
    //   - int? GP id when user has a valid NameIdentifier claim mapped to a GP
    //   - null when claim is missing/invalid or no GP is linked
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    private async Task<int?> GetGpIdFromClaims()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId)) return null;
        var gpForUser = await _context.GeneralPractitioners.FirstOrDefaultAsync(gp => gp.UserId == userId);
        return gpForUser?.GeneralPractitionerId;
    }
}