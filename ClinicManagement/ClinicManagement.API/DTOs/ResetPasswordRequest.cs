
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Api.DTOs
{
    public class ResetPasswordRequest
    {
        [Required]
        [StringLength(128, MinimumLength = 8)]
        public string NewPassword { get; set; } = "";
    }
}
