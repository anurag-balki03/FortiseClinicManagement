
using ClinicManagement.Api.Data;
using ClinicManagement.Api.DTOs.DoctorSchedules;
using ClinicManagement.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClinicManagement.Api.Controllers
{
    [ApiController]
    [Route("api/doctor-schedules")]
    [Authorize]
    public class DoctorSchedulesController : ControllerBase
    {
        private readonly ClinicDbContext _context;

        public DoctorSchedulesController(ClinicDbContext context)
        {
            _context = context;
        }

        // =========================================
        // GET: api/doctor-schedules
        // Admin and Receptionist: all schedules
        // Doctor: own schedules only
        // =========================================

        [HttpGet]
        public async Task<IActionResult> GetAllSchedules()
        {
            var role = User.FindFirstValue(ClaimTypes.Role);

            var query = _context.DoctorSchedules
                .Include(s => s.Doctor)
                .AsQueryable();

            if (role == "Doctor")
            {
                if (!TryGetCurrentUserId(out int doctorId))
                    return Unauthorized();

                query = query.Where(s => s.DoctorId == doctorId);
            }
            else if (role != "Admin" && role != "Receptionist")
            {
                return Forbid();
            }

            var schedules = await query
                .OrderBy(s => s.Doctor!.FullName)
                .ThenBy(s => s.DayOfWeek)
                .Select(s => new DoctorScheduleResponse
                {
                    ScheduleId = s.ScheduleId,
                    DoctorId = s.DoctorId,
                    DoctorName = s.Doctor!.FullName,
                    DayOfWeek = s.DayOfWeek,
                    DayName = GetDayName(s.DayOfWeek),
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    SlotDurationMinutes = s.SlotDurationMinutes,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt
                })
                .ToListAsync();

            return Ok(schedules);
        }

        // =========================================
        // GET: api/doctor-schedules/doctor/2
        // =========================================

        [HttpGet("doctor/{doctorId:int}")]
        public async Task<IActionResult> GetDoctorSchedules(int doctorId)
        {
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (role == "Doctor")
            {
                if (!TryGetCurrentUserId(out int currentUserId))
                    return Unauthorized();

                if (currentUserId != doctorId)
                    return Forbid();
            }
            else if (role != "Admin" && role != "Receptionist")
            {
                return Forbid();
            }

            var schedules = await _context.DoctorSchedules
                .Where(s => s.DoctorId == doctorId)
                .OrderBy(s => s.DayOfWeek)
                .Select(s => new DoctorScheduleResponse
                {
                    ScheduleId = s.ScheduleId,
                    DoctorId = s.DoctorId,
                    DoctorName = s.Doctor!.FullName,
                    DayOfWeek = s.DayOfWeek,
                    DayName = GetDayName(s.DayOfWeek),
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    SlotDurationMinutes = s.SlotDurationMinutes,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt
                })
                .ToListAsync();

            return Ok(schedules);
        }

        // =========================================
        // POST: api/doctor-schedules
        // Admin only
        // =========================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateSchedule(
            [FromBody] DoctorScheduleRequest request)
        {
            if (request.StartTime >= request.EndTime)
            {
                return BadRequest(new
                {
                    message = "End time must be later than start time."
                });
            }

            if (request.StartTime.Second != 0 ||
                request.EndTime.Second != 0)
            {
                return BadRequest(new
                {
                    message = "Schedule times must use whole minutes."
                });
            }

            var doctor = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.UserId == request.DoctorId &&
                    u.Role == 2 &&
                    u.IsActive);

            if (doctor == null)
            {
                return BadRequest(new
                {
                    message = "The selected doctor does not exist or is inactive."
                });
            }

            var alreadyExists = await _context.DoctorSchedules
                .AnyAsync(s =>
                    s.DoctorId == request.DoctorId &&
                    s.DayOfWeek == request.DayOfWeek);

            if (alreadyExists)
            {
                return Conflict(new
                {
                    message = "A schedule already exists for this doctor's selected day. Update the existing schedule instead."
                });
            }

            var schedule = new DoctorSchedule
            {
                DoctorId = request.DoctorId,
                DayOfWeek = request.DayOfWeek,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                SlotDurationMinutes = request.SlotDurationMinutes,
                IsActive = request.IsActive
            };

            _context.DoctorSchedules.Add(schedule);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    message = "A schedule for this doctor and day already exists."
                });
            }

            return CreatedAtAction(
                nameof(GetDoctorSchedules),
                new { doctorId = schedule.DoctorId },
                new
                {
                    message = "Doctor schedule created successfully.",
                    scheduleId = schedule.ScheduleId
                });
        }

        // =========================================
        // PUT: api/doctor-schedules/1
        // Admin only
        // =========================================

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateSchedule(
            int id,
            [FromBody] DoctorScheduleRequest request)
        {
            if (request.StartTime >= request.EndTime)
            {
                return BadRequest(new
                {
                    message = "End time must be later than start time."
                });
            }

            if (request.StartTime.Second != 0 ||
                request.EndTime.Second != 0)
            {
                return BadRequest(new
                {
                    message = "Schedule times must use whole minutes."
                });
            }

            var schedule = await _context.DoctorSchedules
                .FirstOrDefaultAsync(s => s.ScheduleId == id);

            if (schedule == null)
                return NotFound(new { message = "Schedule not found." });

            var doctor = await _context.Users
                .AnyAsync(u =>
                    u.UserId == request.DoctorId &&
                    u.Role == 2 &&
                    u.IsActive);

            if (!doctor)
            {
                return BadRequest(new
                {
                    message = "The selected doctor does not exist or is inactive."
                });
            }

            var duplicate = await _context.DoctorSchedules
                .AnyAsync(s =>
                    s.ScheduleId != id &&
                    s.DoctorId == request.DoctorId &&
                    s.DayOfWeek == request.DayOfWeek);

            if (duplicate)
            {
                return Conflict(new
                {
                    message = "A schedule already exists for this doctor and day."
                });
            }

            schedule.DoctorId = request.DoctorId;
            schedule.DayOfWeek = request.DayOfWeek;
            schedule.StartTime = request.StartTime;
            schedule.EndTime = request.EndTime;
            schedule.SlotDurationMinutes = request.SlotDurationMinutes;
            schedule.IsActive = request.IsActive;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    message = "The schedule conflicts with an existing schedule."
                });
            }

            return Ok(new
            {
                message = "Doctor schedule updated successfully."
            });
        }

        // =========================================
        // PATCH: api/doctor-schedules/1/deactivate
        // Admin only
        // =========================================

        [HttpPatch("{id:int}/deactivate")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeactivateSchedule(int id)
        {
            var schedule = await _context.DoctorSchedules
                .FirstOrDefaultAsync(s => s.ScheduleId == id);

            if (schedule == null)
                return NotFound(new { message = "Schedule not found." });

            schedule.IsActive = false;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Doctor schedule deactivated successfully."
            });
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

        private static string GetDayName(byte day)
        {
            return day switch
            {
                0 => "Sunday",
                1 => "Monday",
                2 => "Tuesday",
                3 => "Wednesday",
                4 => "Thursday",
                5 => "Friday",
                6 => "Saturday",
                _ => "Unknown"
            };
        }
    }
}
