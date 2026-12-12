
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Api.DTOs.DoctorSchedules
{
    public class DoctorScheduleRequest
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int DoctorId { get; set; }

        [Range(0, 6)]
        public byte DayOfWeek { get; set; }

        [Required]
        public TimeOnly StartTime { get; set; }

        [Required]
        public TimeOnly EndTime { get; set; }

        [Range(5, 240)]
        public short SlotDurationMinutes { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
