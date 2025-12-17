using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PatientController : ControllerBase
    {
        private readonly AppDbContext _db;

        public PatientController(AppDbContext db)
        {
            _db = db;
        }

        // GET: api/Patient
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves the dashboard information for the authenticated patient.
        // EXPECTED_OUTCOME: Successful status code (200).
        // TEST_FILE: Controllers/PatientController.cs
        // === REPORT COMMENT END ===
        [HttpGet]
        public async Task<IActionResult> GetDashboard()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var patient = await _db.Patients.Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == Int32.Parse(userId));
            if (patient == null)
                return NotFound();

            return Ok(patient);
        }
    }
}
