
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Api.DTOs.Appointments
{
    public class CancelAppointmentRequest
    {
        [StringLength(500)]
        public string? CancellationReason { get; set; }
    }
}
