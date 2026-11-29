
namespace ClinicManagement.MVC.Models
{
    public class LoginResponse
    {
        public string Token { get; set; } = "";

        public DateTimeOffset ExpiresAt { get; set; }

        public int UserId { get; set; }

        public string FullName { get; set; } = "";

        public string Username { get; set; } = "";

        public string Role { get; set; } = "";
    }
}
