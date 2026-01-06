using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using System.Security.Claims;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    [Authorize(Roles = "Specialist")]
    public class NotificationsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public NotificationsController(AppDbContext context)
        {
            _context = context;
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
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(System.Collections.Generic.List<Server.Models.Notification>))]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetMyNotifications()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return Unauthorized("UserId ontbreekt in token.");

            int userId = int.Parse(userIdClaim.Value);

            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            if (!notifications.Any())
                return NoContent();

            return Ok(notifications);
        }

        /// <summary>
        /// Haalt één notificatie op via Id, alleen als deze behoort tot de ingelogde specialist.
        /// </summary>
        /// <param name="id">Id van de notificatie</param>
        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Server.Models.Notification))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetNotificationById(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return Unauthorized("UserId ontbreekt in token.");

            int userId = int.Parse(userIdClaim.Value);

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationId == id && n.UserId == userId);

            if (notification == null)
                return NotFound();

            return Ok(notification);
        }

        /// <summary>
        /// Markeert een notificatie als gelezen.
        /// </summary>
        /// <param name="id">Id van de notificatie</param>
        [HttpPut("{id:int}/mark-as-read")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Server.Models.Notification))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return Unauthorized("UserId ontbreekt in token.");

            int userId = int.Parse(userIdClaim.Value);

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationId == id && n.UserId == userId);

            if (notification == null)
                return NotFound();

            notification.ReadAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(notification);
        }
    }
}
