
namespace ClinicManagement.Api.Entities
{
    public class Patient
    {
        public int PatientId { get; set; }

        public string PatientNumber { get; private set; } = "";

        public string FullName { get; set; } = "";

        public byte Gender { get; set; }

        public DateOnly? DateOfBirth { get; set; }

        public short? AgeAtRegistration { get; set; }

        public string? BloodGroup { get; set; }

        public string MobileNumber { get; set; } = "";

        public string? AlternateMobileNumber { get; set; }

        public string? Address { get; set; }

        public int CreatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? UpdatedByUserId { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public User CreatedByUser { get; set; } = null!;

        public User? UpdatedByUser { get; set; }
    }
}
