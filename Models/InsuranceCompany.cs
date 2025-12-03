using System.ComponentModel.DataAnnotations;

namespace Server.Models
{
    public class InsuranceCompany
    {
        public int InsuranceCompanyId { get; set; }

        public string? Name { get; set; }

        public ICollection<Appointment>? Appointments { get; set; }
    }
}
