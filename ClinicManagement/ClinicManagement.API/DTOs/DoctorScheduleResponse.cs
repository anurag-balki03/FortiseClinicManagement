
namespace ClinicManagement.Api.DTOs.DoctorSchedules
{
    public class DoctorScheduleResponse
    {
        public int ScheduleId { get; set; }

        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public byte DayOfWeek { get; set; }

        public string DayName { get; set; } = string.Empty;

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public short SlotDurationMinutes { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
