
namespace ClinicManagement.Api.DTOs.Appointments
{
    public class AppointmentResponse
    {
        public int AppointmentId { get; set; }

        public int SlotId { get; set; }

        public int PatientId { get; set; }

        public string PatientNumber { get; set; } = string.Empty;

        public string PatientName { get; set; } = string.Empty;

        public string PatientMobileNumber { get; set; } = string.Empty;

        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? Reason { get; set; }

        public DateTime BookedAt { get; set; }

        public DateTime? CancelledAt { get; set; }

        public string? CancellationReason { get; set; }
    }
}
