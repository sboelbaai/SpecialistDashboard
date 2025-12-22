using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;

namespace Server.Controllers;

 // === REPORT COMMENT START ===
 // GET: api/Patient
 // DESCRIPTION: Retrieves the personal dashboard and medical data for the patient.
 // EXPECTED_OUTCOME: 200 OK with Patient/User data.
 // === REPORT COMMENT END ===

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<PatientController> _logger;

    public PatientController(AppDbContext context, ILogger<PatientController> logger)
    {
        private readonly AppDbContext _db;
        public PatientController(AppDbContext db) => _db = db;
                
        // Extract userId from the access token
        var patient = await GetPatientFromClaims();
        if (patient == null)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var patient = await _db.Patients.Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == Int32.Parse(userId));

            if (patient == null) return NotFound();
            return Ok(patient);
        }
    }
    
    
     // === REPORT COMMENT START ===
      // DESCRIPTION: Retrieves notifications ordered descending by createdAt date to a limit set by the query parameter.
      // EXPECTED_OUTCOME:
      //   - 200 OK: Up [limit] notification objects
      //   - 204 No Content: No recent notificaitons available
      //   - 500 Error: Unexpected server error
      // TEST_FILE: Controllers/PatientController.cs
      // === REPORT COMMENT END ===
    
    [HttpGet("notifications", Name = "GetNotifications")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> GetNotifications([FromQuery] int limit = 0)
    {        
        // Extract userId from the access token
        var patient = await GetPatientFromClaims();
        if (patient == null)
        {
            return Unauthorized("Invalid user token.");
        }
        
        try
        {
            // Retrieve all appointments for the current patient
            var query = _context.Notifications
                .OrderByDescending(a => a.CreatedAt)
                .Where(a => a.UserId == patient.UserId)
                .Select(a => new
                {
                    notificationId = a.NotificationId,
                    title = a.Title,
                    message = a.Message,
                    type = a.Type,
                    createdAt = a.CreatedAt,
                    isRead = a.ReadAt
                });

            var notifications = limit > 0 
                ? await query.Take(limit).ToListAsync() 
                : await query.ToListAsync();

            if (notifications.Count == 0)
            {
                return NoContent(); // 204 when no notifications are found
            }

            return Ok(notifications); // 200 with notification data
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while retrieving notifications.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
    
    private async Task<Patient?> GetPatientFromClaims()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            return null;
        }

        var patientForUser = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
        return patientForUser;
    }
}
