namespace Server.Models
{
    public class PatientRegisterRequest
    {
        // User fields

        public string FirstName { get; set; } = null!;
        public string? Infix { get; set; }
        public string LastName { get; set; } = null!;
        public string Street { get; set; }
        public string HouseNumber { get; set; }
        public string City { get; set; }
        public string ZipCode { get; set; }
        public string Email { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public DateOnly? DateOfBirth { get; set; }
        public int GeneralPractitionerId { get; set; }
        public int InsuranceCompanyId { get; set; }
        public string Password { get; set; } = null!;
    }
}
