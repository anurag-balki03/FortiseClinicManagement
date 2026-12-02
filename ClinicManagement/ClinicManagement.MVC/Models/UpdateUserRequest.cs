
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.MVC.Models
{
    public class UpdateUserRequest
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(50)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Username is required.")]
        [StringLength(50)]
        public string Username { get; set; } = "";

        [Range(1, 3, ErrorMessage = "Please select a valid role.")]
        public int Role { get; set; }
    }
}
