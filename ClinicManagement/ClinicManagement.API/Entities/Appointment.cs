namespace ClinicManagement.Api.Entities
{
    public class Appointment
    {
        public int AppointmentId { get; set; }

        public int SlotId { get; set; }

        public int PatientId { get; set; }

        public int BookedByUserId { get; set; }

        public string Status { get; set; } = "Booked";

        public string? Reason { get; set; }

        public DateTime BookedAt { get; set; }

        public DateTime? CancelledAt { get; set; }

        public int? CancelledByUserId { get; set; }

        public string? CancellationReason { get; set; }

        public DateTime? CompletedAt { get; set; }

        public AppointmentSlot? Slot { get; set; }

        public Patient? Patient { get; set; }

        public User? BookedByUser { get; set; }

        public User? CancelledByUser { get; set; }
    }
}