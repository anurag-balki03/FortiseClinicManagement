
using ClinicManagement.Api.Data;
using ClinicManagement.Api.DTOs.AppointmentSlots;
using ClinicManagement.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClinicManagement.Api.Controllers
{
    [ApiController]
    [Route("api/appointment-slots")]
    [Authorize]
    public class AppointmentSlotsController : ControllerBase
    {
        private readonly ClinicDbContext _context;

        public AppointmentSlotsController(ClinicDbContext context)
        {
            _context = context;
        }

        // =========================================
        // POST: api/appointment-slots/generate
        // Admin only
        // =========================================

        [HttpPost("generate")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GenerateSlots(
            [FromQuery] int doctorId,
            [FromQuery] DateOnly date)
        {
            if (doctorId <= 0)
                return BadRequest(new { message = "Invalid doctor ID." });

            DateOnly today = GetIndiaToday();

            if (date < today)
            {
                return BadRequest(new
                {
                    message = "Slots cannot be generated for a past date."
                });
            }

            var doctor = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == doctorId &&
                    u.Role == 2 &&
                    u.IsActive);

            if (doctor == null)
            {
                return BadRequest(new
                {
                    message = "The selected doctor does not exist or is inactive."
                });
            }

            byte dayOfWeek = (byte)date.DayOfWeek;

            var schedule = await _context.DoctorSchedules
                .FirstOrDefaultAsync(s =>
                    s.DoctorId == doctorId &&
                    s.DayOfWeek == dayOfWeek &&
                    s.IsActive);

            if (schedule == null)
            {
                return BadRequest(new
                {
                    message = "No active schedule exists for this doctor on the selected day."
                });
            }

            var existingSlots = await _context.AppointmentSlots
                .Where(s =>
                    s.DoctorId == doctorId &&
                    s.SlotDate == date)
                .Select(s => new
                {
                    s.StartTime,
                    s.EndTime
                })
                .ToListAsync();

            var existingStartTimes = existingSlots
                .Select(s => s.StartTime)
                .ToHashSet();

            var newSlots = new List<AppointmentSlot>();

            TimeOnly currentTime = schedule.StartTime;

            while (currentTime.AddMinutes(
                       schedule.SlotDurationMinutes) <= schedule.EndTime)
            {
                TimeOnly slotEnd = currentTime.AddMinutes(
                    schedule.SlotDurationMinutes);

                if (!existingStartTimes.Contains(currentTime))
                {
                    newSlots.Add(new AppointmentSlot
                    {
                        DoctorId = doctorId,
                        SlotDate = date,
                        StartTime = currentTime,
                        EndTime = slotEnd,
                        Status = "Available"
                    });
                }

                currentTime = slotEnd;
            }

            if (newSlots.Count == 0)
            {
                return Ok(new
                {
                    message = "No new slots were required. Existing slots were preserved.",
                    generatedCount = 0
                });
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                _context.AppointmentSlots.AddRange(newSlots);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                return Conflict(new
                {
                    message = "Some slots may already have been generated. Retrieve availability to check the current slots."
                });
            }

            return Ok(new
            {
                message = "Appointment slots generated successfully.",
                doctorId,
                doctorName = doctor.FullName,
                date,
                generatedCount = newSlots.Count
            });
        }

        // =========================================
        // GET: api/appointment-slots/availability
        // Optional doctorId
        // =========================================

        [HttpGet("availability")]
        public async Task<IActionResult> GetAvailability(
            [FromQuery] DateOnly date,
            [FromQuery] int? doctorId)
        {
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (!TryGetCurrentUserId(out int currentUserId))
                return Unauthorized();

            if (role == "Doctor")
            {
                if (doctorId.HasValue && doctorId.Value != currentUserId)
                    return Forbid();

                doctorId = currentUserId;
            }
            else if (role != "Admin" && role != "Receptionist")
            {
                return Forbid();
            }

            var query = _context.AppointmentSlots
                .AsNoTracking()
                .Where(s => s.SlotDate == date);

            if (doctorId.HasValue)
            {
                query = query.Where(s => s.DoctorId == doctorId.Value);
            }

            var slots = await query
                .OrderBy(s => s.Doctor!.FullName)
                .ThenBy(s => s.StartTime)
                .Select(s => new AppointmentSlotResponse
                {
                    SlotId = s.SlotId,
                    DoctorId = s.DoctorId,
                    DoctorName = s.Doctor!.FullName,
                    SlotDate = s.SlotDate,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,

                    Status = _context.Appointments.Any(a =>
                        a.SlotId == s.SlotId &&
                        a.Status != "Cancelled")
                            ? "Booked"
                            : s.Status
                })
                .ToListAsync();

            return Ok(slots);
        }

        // =========================================
        // HELPERS
        // =========================================

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out userId);
        }

        private static DateOnly GetIndiaToday()
        {
            return DateOnly.FromDateTime(
                DateTime.UtcNow.AddHours(5.5));
        }
    }
}
