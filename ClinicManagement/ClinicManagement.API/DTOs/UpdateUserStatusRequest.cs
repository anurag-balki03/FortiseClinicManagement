
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Api.DTOs
{
    public class UpdateUserStatusRequest
    {
        [Required]
        public bool? IsActive { get; set; }
    }
}
