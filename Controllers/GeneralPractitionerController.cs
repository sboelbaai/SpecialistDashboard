
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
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

    [Authorize]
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
        
        // Extract userId from the access token
        var generalPractitionerId = await GetGpIdFromClaims();
        
        if (generalPractitionerId == null)
        {
            return Unauthorized(new { message = "Missing or invalid user identity in access token" });
        }
        
        var recentRequests = await _context.HealthRecords
            .Include(hr => hr.Patient)
                .ThenInclude(p => p.User)
            .Include(hr => hr.Specialist)
                .ThenInclude(s => s.User)
            .Include(hr => hr.GeneralPractitioner)
                .ThenInclude(gp => gp.User)
            .Where(hr => hr.GeneralPractitionerId == generalPractitionerId)
            .OrderByDescending(hr => hr.PermissionGivenAt)
            .ToListAsync();
        
        var result = recentRequests.Select(hr => new {
            healthRecordId = hr.HealthRecordId,
            content = hr.Content,
            permissionGivenAt = hr.PermissionGivenAt,
            patient = new {
                user = new {
                    name = ((hr.Patient?.User?.FirstName ?? "") + (string.IsNullOrEmpty(hr.Patient?.User?.Infix) ? " " : " " + hr.Patient?.User?.Infix + " ") + (hr.Patient?.User?.LastName ?? "")).Trim()
                }
            },
            specialist = new {
                user = new {
                    name = ((hr.Specialist?.User?.FirstName ?? "") + (string.IsNullOrEmpty(hr.Specialist?.User?.Infix) ? " " : " " + hr.Specialist?.User?.Infix + " ") + (hr.Specialist?.User?.LastName ?? "")).Trim()
                }
            },
            generalPractitioner = new {
                user = new {
                    name = ((hr.GeneralPractitioner?.User?.FirstName ?? "") + (string.IsNullOrEmpty(hr.GeneralPractitioner?.User?.Infix) ? " " : " " + hr.GeneralPractitioner?.User?.Infix + " ") + (hr.GeneralPractitioner?.User?.LastName ?? "")).Trim()
                }
            }
        }).ToList();

        if (result.Count == 0)
        {
            return NoContent(); // 204 when no recent dossier requests
        }

        return Ok(result); // 200 with flattened data
    }

    [Authorize]
    [HttpGet("recent-completed-research", Name = "GetRecentCompletedResearch")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Appointment>))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<Appointment>>> GetRecentCompletedResearch()
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves completed research appointments where the GP has NOT yet received permission to view results.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Appointment records without permission granted to this GP
        //   - 204 No Content: No completed research found without permission for the given GP
        //   - 401 Unauthorized: Missing required generalPractitionerId
        //   - 404 Not Found: Provided generalPractitionerId does not exist
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/GeneralPractitionerController.cs
        // === REPORT COMMENT END ===
        
        // Extract userId from the access token
        var generalPractitionerId = await GetGpIdFromClaims();
        
        if (generalPractitionerId == null)
        {
            return Unauthorized(new { message = "Missing or invalid user identity in access token" });
        }
        
        // Get completed appointments where the patient belongs to this GP
        // AND where there is NO permission granted to this GP yet
        var recentCompleted = await _context.Appointments
            .Include(a => a.Patient)
                .ThenInclude(p => p.User)
            .Include(a => a.Specialist)
                .ThenInclude(s => s.User)
            .Include(a => a.Treatment)
            .Where(a => (a.Results != null || a.Status == "Completed") 
                     && a.Patient.GeneralPractitionerId == generalPractitionerId
                     && !_context.AppointmentResultPermissions.Any(arp => 
                         arp.AppointmentId == a.AppointmentId 
                         && arp.ReceiverId == generalPractitionerId
                         && arp.PermissionGivenAt != null))
            .OrderByDescending(a => a.ScheduledAt)
            .ToListAsync();

        if (recentCompleted.Count == 0)
        {
            return NoContent(); // 204 when no completed research found
        }

        return Ok(recentCompleted); // 200 with data
    }

    [Authorize]
    [HttpGet("approved-research-results", Name = "GetApprovedResearchResults")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetApprovedResearchResults()
    {
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves research results where permission has been given (PermissionGivenAt is not null), filtered by ReceiverId.
        // EXPECTED_OUTCOME:
        //   - 200 OK: List of Appointments with approved results for the logged-in GP
        //   - 204 No Content: No approved research results found for the GP
        //   - 401 Unauthorized: Missing or invalid user identity
        //   - 500 Error: Unexpected server error
        // TEST_FILE: Controllers/GeneralPractitionerController.cs
        // === REPORT COMMENT END ===
        
        // Extract GP ID from the access token
        var generalPractitionerId = await GetGpIdFromClaims();
        
        if (generalPractitionerId == null)
        {
            return Unauthorized(new { message = "Missing or invalid user identity in access token" });
        }
        
        var approvedResults = await _context.AppointmentResultPermissions
            .Where(arp => arp.PermissionGivenAt != null && arp.ReceiverId == generalPractitionerId && arp.Appointment != null)
            .Include(arp => arp.Appointment!)
                .ThenInclude(a => a.Patient)
                    .ThenInclude(p => p.User)
            .Include(arp => arp.Appointment!)
                .ThenInclude(a => a.Specialist)
                    .ThenInclude(s => s.User)
            .Include(arp => arp.Appointment!)
                .ThenInclude(a => a.Treatment)
            .Select(arp => new {
                appointmentId = arp.Appointment!.AppointmentId,
                permissionGivenAt = arp.PermissionGivenAt,
                patient = new {
                    user = new {
                        name = (arp.Appointment!.Patient!.User!.FirstName + (string.IsNullOrEmpty(arp.Appointment!.Patient!.User!.Infix) ? " " : " " + arp.Appointment!.Patient!.User!.Infix + " ") + arp.Appointment!.Patient!.User!.LastName).Trim()
                    }
                },
                specialist = new {
                    user = new {
                        name = (arp.Appointment!.Specialist!.User!.FirstName + (string.IsNullOrEmpty(arp.Appointment!.Specialist!.User!.Infix) ? " " : " " + arp.Appointment!.Specialist!.User!.Infix + " ") + arp.Appointment!.Specialist!.User!.LastName).Trim()
                    }
                },
                treatment = new {
                    name = arp.Appointment!.Treatment!.Name
                },
                results = arp.Appointment!.Results,
                scheduledAt = arp.Appointment!.ScheduledAt
            })
            .OrderByDescending(a => a.scheduledAt)
            .ToListAsync();

        if (approvedResults.Count == 0)
        {
            return NoContent(); // 204 when no approved results
        }

        return Ok(approvedResults); // 200 with approved results
    }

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
}