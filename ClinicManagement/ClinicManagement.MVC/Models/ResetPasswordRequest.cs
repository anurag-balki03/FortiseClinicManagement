
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ClinicManagement.MVC.Models
{
    public class ResetPasswordRequest
    {
        [Required(ErrorMessage = "New password is required.")]
        [StringLength(
            128,
            MinimumLength = 8,
            ErrorMessage =
                "Password must contain between 8 and 128 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Please confirm the password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare(
            nameof(NewPassword),
            ErrorMessage = "Passwords do not match.")]
        [JsonIgnore]
        public string ConfirmPassword { get; set; } = "";
    }
}
