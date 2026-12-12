
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Api.DTOs.Appointments
{
    public class CreateAppointmentRequest
    {
        [Range(1, int.MaxValue)]
        public int SlotId { get; set; }

        [Range(1, int.MaxValue)]
        public int PatientId { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }
    }
}
