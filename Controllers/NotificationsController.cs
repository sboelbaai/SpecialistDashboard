using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using System.Security.Claims;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Specialist")]
    public class NotificationsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<NotificationsController> _logger;

        public NotificationsController(AppDbContext context, ILogger<NotificationsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // === REPORT COMMENT START ===
        // GET: api/notifications
        // TEST_CASE: DZH-30
        // DESCRIPTION: Retrieves all notifications for the logged-in specialist, ordered by newest first.
        // EXPECTED_OUTCOME:
        //   - 200 OK: List of notifications
        //   - 204 No Content: No notifications available
        //   - 401 Unauthorized: Invalid or missing token
        // TEST_FILE: Controllers/NotificationsController.cs
        // === REPORT COMMENT END ===
        [HttpGet(Name = "GetMyNotifications")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<Notification>))]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetMyNotifications()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                _logger.LogWarning("UserId missing in token claims");
                return Unauthorized("UserId ontbreekt in token.");
            }

            if (!int.TryParse(userIdClaim.Value, out int userId))
            {
                _logger.LogWarning("Invalid UserId format in token: {UserId}", userIdClaim.Value);
                return Unauthorized("Ongeldig UserId formaat.");
            }

            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new
                {
                    notificationId = n.NotificationId,
                    title = n.Title,
                    message = n.Message,
                    type = n.Type,
                    createdAt = n.CreatedAt,
                    readAt = n.ReadAt,
                    isRead = n.ReadAt != null
                })
                .ToListAsync();

            if (!notifications.Any())
            {
                _logger.LogInformation("No notifications found for UserId: {UserId}", userId);
                return NoContent();
            }

            _logger.LogInformation("Retrieved {Count} notifications for UserId: {UserId}", notifications.Count, userId);
            return Ok(notifications);
        }

        // === REPORT COMMENT START ===
        // GET: api/notifications/{id}
        // TEST_CASE: DZH-30
        // DESCRIPTION: Retrieves a single notification by ID, only if it belongs to the logged-in specialist.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Notification details
        //   - 404 Not Found: Notification does not exist or does not belong to user
        //   - 401 Unauthorized: Invalid or missing token
        // TEST_FILE: Controllers/NotificationsController.cs
        // === REPORT COMMENT END ===
        [HttpGet("{id:int}", Name = "GetNotificationById")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Notification))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetNotificationById(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                _logger.LogWarning("UserId missing in token claims");
                return Unauthorized("UserId ontbreekt in token.");
            }

            if (!int.TryParse(userIdClaim.Value, out int userId))
            {
                _logger.LogWarning("Invalid UserId format in token: {UserId}", userIdClaim.Value);
                return Unauthorized("Ongeldig UserId formaat.");
            }

            var notification = await _context.Notifications
                .Where(n => n.NotificationId == id && n.UserId == userId)
                .Select(n => new
                {
                    notificationId = n.NotificationId,
                    title = n.Title,
                    message = n.Message,
                    type = n.Type,
                    createdAt = n.CreatedAt,
                    readAt = n.ReadAt,
                    isRead = n.ReadAt != null
                })
                .FirstOrDefaultAsync();

            if (notification == null)
            {
                _logger.LogWarning("Notification {NotificationId} not found for UserId: {UserId}", id, userId);
                return NotFound();
            }

            _logger.LogInformation("Retrieved notification {NotificationId} for UserId: {UserId}", id, userId);
            return Ok(notification);
        }

        // === REPORT COMMENT START ===
        // PUT: api/notifications/{id}/mark-as-read
        // TEST_CASE: DZH-30
        // DESCRIPTION: Marks a notification as read by setting ReadAt timestamp to current UTC time.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Updated notification with ReadAt timestamp
        //   - 404 Not Found: Notification does not exist or does not belong to user
        //   - 401 Unauthorized: Invalid or missing token
        // TEST_FILE: Controllers/NotificationsController.cs
        // === REPORT COMMENT END ===
        [HttpPut("{id:int}/mark-as-read", Name = "MarkNotificationAsRead")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Notification))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                _logger.LogWarning("UserId missing in token claims");
                return Unauthorized("UserId ontbreekt in token.");
            }

            if (!int.TryParse(userIdClaim.Value, out int userId))
            {
                _logger.LogWarning("Invalid UserId format in token: {UserId}", userIdClaim.Value);
                return Unauthorized("Ongeldig UserId formaat.");
            }

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.NotificationId == id && n.UserId == userId);

            if (notification == null)
            {
                _logger.LogWarning("Notification {NotificationId} not found for UserId: {UserId}", id, userId);
                return NotFound();
            }

            // Only update if not already read
            if (notification.ReadAt == null)
            {
                notification.ReadAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                _logger.LogInformation("Notification {NotificationId} marked as read for UserId: {UserId}", id, userId);
            }

            return Ok(new
            {
                notificationId = notification.NotificationId,
                title = notification.Title,
                message = notification.Message,
                type = notification.Type,
                createdAt = notification.CreatedAt,
                readAt = notification.ReadAt,
                isRead = true
            });
        }

        // === REPORT COMMENT START ===
        // GET: api/notifications/unread-count
        // TEST_CASE: DZH-30
        // DESCRIPTION: Returns the count of unread notifications for the logged-in specialist.
        // EXPECTED_OUTCOME:
        //   - 200 OK: Count of unread notifications
        //   - 401 Unauthorized: Invalid or missing token
        // TEST_FILE: Controllers/NotificationsController.cs
        // === REPORT COMMENT END ===
        [HttpGet("unread-count", Name = "GetUnreadNotificationCount")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                _logger.LogWarning("UserId missing in token claims");
                return Unauthorized("UserId ontbreekt in token.");
            }

            if (!int.TryParse(userIdClaim.Value, out int userId))
            {
                _logger.LogWarning("Invalid UserId format in token: {UserId}", userIdClaim.Value);
                return Unauthorized("Ongeldig UserId formaat.");
            }

            var count = await _context.Notifications
                .Where(n => n.UserId == userId && n.ReadAt == null)
                .CountAsync();

            _logger.LogInformation("Unread notification count for UserId {UserId}: {Count}", userId, count);
            return Ok(new { unreadCount = count });
        }
    }
}