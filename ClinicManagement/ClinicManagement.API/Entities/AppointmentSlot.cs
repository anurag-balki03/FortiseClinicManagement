namespace ClinicManagement.Api.Entities
{
    public class AppointmentSlot
    {
        public int SlotId { get; set; }

        public int DoctorId { get; set; }

        public DateOnly SlotDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public string Status { get; set; } = "Available";

        public DateTime CreatedAt { get; set; }

        public User? Doctor { get; set; }

        public ICollection<Appointment> Appointments { get; set; }
            = new List<Appointment>();
    }
}