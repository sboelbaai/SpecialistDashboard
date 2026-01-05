using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Server.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
[Route("api/[controller]")]
[Authorize(Roles = "GeneralPractitioner")]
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
    // DESCRIPTION: Retrieves all general practitioners (id + name) for selection lists.
    // EXPECTED_OUTCOME: - 200 OK: List of general practitioners - 204 No Content: No practitioners available
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpGet]
    [AllowAnonymous] // Anyone can see the list of doctors (e.g., for registration)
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
    // DESCRIPTION: Retrieves last 5 dossier permission requests for the current GP.
    // EXPECTED_OUTCOME:- 200 OK: List of requests with patient/specialist names and timestamps - 204 No Content: No recent requests for this GP - 403 Forbidden: Authenticated user not linked to a GP record - 401 Unauthorized: Missing or invalid token
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpGet("recent-dossier-requests", Name = "GetRecentDossierRequests")]
    public async Task<ActionResult> GetRecentDossierRequests()
    {
        var (hasUserId, generalPractitionerId) = await TryGetGpIdFromClaims();
        if (!hasUserId) return Unauthorized();
        if (generalPractitionerId == null) return Forbid(); 
        
        var recentRequests = await _context.HealthRecords
            .Include(hr => hr.Patient).ThenInclude(p => p.User)
            .Include(hr => hr.Specialist).ThenInclude(s => s.User)
            .Where(hr => hr.GeneralPractitionerId == generalPractitionerId && hr.PermissionGivenAt == null)
            .OrderByDescending(hr => hr.HealthRecordId)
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
    // DESCRIPTION: Retrieves the 5 most recent completed research appointments (with results), filtered by General Practitioner.
    // EXPECTED_OUTCOME:
    //   - 200 OK: Up to 5 Appointment records including Patient, Specialist, Treatment, and Results
    //   - 204 No Content: No completed research found for the given GP
    //   - 401 Unauthorized: Missing required generalPractitionerId
    //   - 404 Not Found: Provided generalPractitionerId does not exist
    //   - 500 Error: Unexpected server error
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpGet("recent-completed-research", Name = "GetRecentCompletedResearch")]
    public async Task<ActionResult<IEnumerable<Appointment>>> GetRecentCompletedResearch()
    {
        var (hasUserId, generalPractitionerId) = await TryGetGpIdFromClaims();
        if (!hasUserId) return Unauthorized();
        if (generalPractitionerId == null) return Forbid();
        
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
    // DESCRIPTION: Retrieves research results that specialists approved for the current GP.
    // EXPECTED_OUTCOME: - 200 OK: List with patient/specialist/treatment/result details- 204 No Content: No approved results for this GP - 403 Forbidden: Authenticated user not linked to a GP record- 401 Unauthorized: Missing or invalid token
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpGet("approved-research-results", Name = "GetApprovedResearchResults")]
    public async Task<ActionResult> GetApprovedResearchResults()
    {
        var (hasUserId, generalPractitionerId) = await TryGetGpIdFromClaims();
        if (!hasUserId) return Unauthorized();
        if (generalPractitionerId == null) return Forbid();
        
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
    // GET: api/GeneralPractitioner/patients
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
    // GET: api/GeneralPractitioner/treatments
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
    // POST: api/GeneralPractitioner/referrals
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
    // INTERNAL: Helper (non-endpoint)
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
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            return null;
        }

        var gpForUser = await _context.GeneralPractitioners.FirstOrDefaultAsync(gp => gp.UserId == userId);
        return gpForUser?.GeneralPractitionerId;
    }

    // === REPORT COMMENT START ===
    // POST: api/GeneralPractitioner/dossier-requests/{healthRecordId}/send
    // DESCRIPTION: Sends (publishes) a medical dossier to a specialist, updating PermissionGivenAt timestamp.
    // EXPECTED_OUTCOME: 200 OK with updated dossier, 404 when dossier not found for this GP, 401/403 when user unauthorized.
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpPost("dossier-requests/{healthRecordId:int}/send")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SendDossierToSpecialist(int healthRecordId)
    {
        try
        {
            var (hasUserId, generalPractitionerId) = await TryGetGpIdFromClaims();
            if (!hasUserId) return Unauthorized();
            if (generalPractitionerId == null) return Forbid();

            var record = await _context.HealthRecords
                .Include(hr => hr.Patient).ThenInclude(p => p.User)
                .Include(hr => hr.Specialist).ThenInclude(s => s.User)
                .FirstOrDefaultAsync(hr => hr.HealthRecordId == healthRecordId && hr.GeneralPractitionerId == generalPractitionerId);

            if (record == null)
                return NotFound(new { message = "Medisch dossier niet gevonden voor deze huisarts." });

            record.PermissionGivenAt = DateTime.UtcNow;
            var changesCount = await _context.SaveChangesAsync();

            return Ok(new
            {
                healthRecordId = record.HealthRecordId,
                content = record.Content,
                permissionGivenAt = record.PermissionGivenAt,
                patient = new { user = new { name = $"{record.Patient?.User?.FirstName} {record.Patient?.User?.LastName}".Trim() } },
                specialist = new { user = new { name = $"{record.Specialist?.User?.FirstName} {record.Specialist?.User?.LastName}".Trim() } }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while sending dossier {HealthRecordId} to specialist", healthRecordId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Er ging iets mis bij het verzenden van het dossier." });
        }
    }


    // GET: api/GeneralPractitioner/medical-dossiers
    // DESCRIPTION: Retrieves all patients for the current GP with their latest medical dossier.
    // EXPECTED_OUTCOME: 200 OK with patient + dossier data, 204 No Content when GP has no patients, 403 when user is not linked to a GP.
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpGet("medical-dossiers")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMedicalDossiers()
    {
        try
        {
            var (hasUserId, generalPractitionerId) = await TryGetGpIdFromClaims();
            if (!hasUserId) return Unauthorized();
            if (generalPractitionerId == null) return Forbid();

            var dossiers = await _context.Patients
                .Where(p => p.GeneralPractitionerId == generalPractitionerId)
                .Include(p => p.User)
                .Select(p => new
                {
                    patientId = p.PatientId,
                    patientName = ($"{p.User.FirstName} {(string.IsNullOrWhiteSpace(p.User.Infix) ? string.Empty : p.User.Infix + " ")}{p.User.LastName}").Trim(),
                    healthRecord = _context.HealthRecords
                        .Where(hr => hr.PatientId == p.PatientId && hr.GeneralPractitionerId == generalPractitionerId)
                        .OrderByDescending(hr => hr.PermissionGivenAt ?? DateTime.MinValue)
                        .Select(hr => new
                        {
                            healthRecordId = hr.HealthRecordId,
                            content = hr.Content,
                            permissionGivenAt = hr.PermissionGivenAt
                        })
                        .FirstOrDefault()
                })
                .ToListAsync();

            if (dossiers.Count == 0) return NoContent();
            return Ok(dossiers);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while fetching medical dossiers for GP");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Er ging iets mis bij het ophalen van de dossiers." });
        }
    }

    // === REPORT COMMENT START ===
    // PUT: api/GeneralPractitioner/medical-dossiers/{patientId}
    // DESCRIPTION: Updates the medical dossier content for a patient belonging to the current GP.
    // EXPECTED_OUTCOME: 200 OK with updated dossier, 404 when dossier/patient not found for this GP, 403 when user is not linked to a GP.
    // TEST_FILE: Controllers/GeneralPractitionerController.cs
    // === REPORT COMMENT END ===
    [HttpPut("medical-dossiers/{patientId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateMedicalDossier(int patientId, [FromBody] UpdateMedicalDossierRequest request)
    {
        if (request == null)
            return BadRequest(new { message = "Ongeldige request body." });

        try
        {
            var (hasUserId, generalPractitionerId) = await TryGetGpIdFromClaims();
            if (!hasUserId) return Unauthorized();
            if (generalPractitionerId == null) return Forbid();

            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PatientId == patientId && p.GeneralPractitionerId == generalPractitionerId);

            if (patient == null)
                return NotFound(new { message = "Patient niet gevonden voor deze huisarts." });

            var record = await _context.HealthRecords
                .FirstOrDefaultAsync(hr => hr.PatientId == patientId && hr.GeneralPractitionerId == generalPractitionerId);

            if (record == null)
                return NotFound(new { message = "Geen medisch dossier gevonden voor deze patient." });

            record.Content = request.Content;
            record.PermissionGivenAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                healthRecordId = record.HealthRecordId,
                content = record.Content,
                permissionGivenAt = record.PermissionGivenAt,
                patientId = patient.PatientId,
                patientName = ($"{patient.User.FirstName} {(string.IsNullOrWhiteSpace(patient.User.Infix) ? string.Empty : patient.User.Infix + " ")}{patient.User.LastName}").Trim()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating medical dossier for patient {PatientId}", patientId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Er ging iets mis bij het opslaan van het dossier." });
        }
    }

    private async Task<(bool hasUserId, int? gpId)> TryGetGpIdFromClaims()
    {
        var userIdClaim = User.FindFirst("UserId");
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            return (false, null);
        }

        var gp = await _context.GeneralPractitioners.FirstOrDefaultAsync(g => g.UserId == userId);
        return (true, gp?.GeneralPractitionerId);
    }
}