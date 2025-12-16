using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;

namespace Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GeneralPractitionerController : Controller
    {
        private readonly AppDbContext _db;
        
        public GeneralPractitionerController(AppDbContext db)
        {
            _db = db;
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
            var practitioners = await _db.GeneralPractitioners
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
    }
}
