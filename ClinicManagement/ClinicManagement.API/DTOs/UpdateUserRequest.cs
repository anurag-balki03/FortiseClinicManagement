
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Api.DTOs
{
    public class UpdateUserRequest
    {
        [Required]
        [StringLength(50)]
        public string FullName { get; set; } = "";

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = "";

        [Range(1, 3)]
        public int Role { get; set; }
    }
}
