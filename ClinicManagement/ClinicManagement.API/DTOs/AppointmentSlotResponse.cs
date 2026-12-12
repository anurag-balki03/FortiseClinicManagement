
namespace ClinicManagement.Api.DTOs.AppointmentSlots
{
    public class AppointmentSlotResponse
    {
        public int SlotId { get; set; }

        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public DateOnly SlotDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public string Status { get; set; } = "Available";
    }
}
