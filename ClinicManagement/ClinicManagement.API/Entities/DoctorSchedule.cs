namespace ClinicManagement.Api.Entities
{
    public class DoctorSchedule
    {
        public int ScheduleId { get; set; }

        public int DoctorId { get; set; }

        public byte DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public short SlotDurationMinutes { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        public User? Doctor { get; set; }
    }
}