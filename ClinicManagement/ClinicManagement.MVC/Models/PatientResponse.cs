
namespace ClinicManagement.MVC.Models
{
    public class PatientResponse
    {
        public int PatientId { get; set; }

        public string PatientNumber { get; set; } = "";

        public string FullName { get; set; } = "";

        public byte Gender { get; set; }

        public string GenderName { get; set; } = "";

        public DateOnly? DateOfBirth { get; set; }

        public short? AgeAtRegistration { get; set; }

        public int? Age { get; set; }

        public bool IsAgeEstimated { get; set; }

        public string? BloodGroup { get; set; }

        public string MobileNumber { get; set; } = "";

        public string? AlternateMobileNumber { get; set; }

        public string? Address { get; set; }

        public int CreatedByUserId { get; set; }

        public string CreatedByName { get; set; } = "";

        public DateTime CreatedAt { get; set; }

        public int? UpdatedByUserId { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
