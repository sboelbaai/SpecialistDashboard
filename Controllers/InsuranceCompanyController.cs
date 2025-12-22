using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;

namespace Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InsuranceCompanyController : Controller
    {
        private readonly AppDbContext _db;
        public InsuranceCompanyController(AppDbContext db) => _db = db;

        // === REPORT COMMENT START ===
        // GET: api/InsuranceCompany
        // DESCRIPTION: Retrieves all insurance companies for registration dropdowns.
        // EXPECTED_OUTCOME: 200 OK with list of companies.
        // === REPORT COMMENT END ===
        [HttpGet]
        public async Task<IActionResult> GetInsuranceCompanies()
        {
            var companies = await _db.InsuranceCompanies.ToListAsync();
            if (companies.Count < 1) return NoContent();
            return Ok(companies);
        }
    }
}
