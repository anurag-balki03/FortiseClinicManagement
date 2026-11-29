
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.MVC.Models
{
    public class CreateUserRequest
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(50)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(50)]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(
            128,
            MinimumLength = 8,
            ErrorMessage =
                "Password must contain between 8 and 128 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Range(1, 3, ErrorMessage = "Please select a valid role.")]
        public int Role { get; set; }
    }
}
