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
        
        public InsuranceCompanyController(AppDbContext db)
        {
            _db = db;
        }
        
        // GET: api/InsuranceCompany
        // === REPORT COMMENT START ===
        // DESCRIPTION: Retrieves all insurance companies
        // EXPECTED_OUTCOME: Successful status code (200).
        // TEST_FILE: Controllers/InsuranceCompanyController.cs
        // === REPORT COMMENT END ===
        [HttpGet]
        public async Task<IActionResult> GetInsuranceCompanies()
        {
            var companies = await _db.InsuranceCompanies.ToListAsync();
            
            if (companies.Count < 1)
            {
                return NoContent();
            }
            
            return Ok(companies);
        }
    }
}
