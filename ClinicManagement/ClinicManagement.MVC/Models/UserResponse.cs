
namespace ClinicManagement.MVC.Models
{
    public class UserResponse
    {
        public int UserId { get; set; }

        public string FullName { get; set; } = "";

        public string Username { get; set; } = "";

        public int Role { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        public string RoleName => Role switch
        {
            1 => "Admin",
            2 => "Doctor",
            3 => "Receptionist",
            _ => "Unknown"
        };
    }
}
