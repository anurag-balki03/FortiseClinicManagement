
using ClinicManagement.Api.Data;
using ClinicManagement.Api.DTOs.Appointments;
using ClinicManagement.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;

namespace ClinicManagement.Api.Controllers
{
    [ApiController]
    [Route("api/appointments")]
    [Authorize]
    public class AppointmentsController : ControllerBase
    {
        private readonly ClinicDbContext _context;

        public AppointmentsController(ClinicDbContext context)
        {
            _context = context;
        }

        // =========================================
        // POST: api/appointments
        // Book an appointment
        // =========================================

        [HttpPost]
        [Authorize(Roles = "Admin,Doctor,Receptionist")]
        public async Task<IActionResult> BookAppointment(
            [FromBody] CreateAppointmentRequest request)
        {
            if (!TryGetCurrentUserId(out int currentUserId))
                return Unauthorized();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var patientExists = await _context.Patients
                    .AnyAsync(p => p.PatientId == request.PatientId);

                if (!patientExists)
                {
                    await transaction.RollbackAsync();

                    return NotFound(new
                    {
                        message = "Patient not found."
                    });
                }

                var slot = await _context.AppointmentSlots
                    .FirstOrDefaultAsync(s => s.SlotId == request.SlotId);

                if (slot == null)
                {
                    await transaction.RollbackAsync();

                    return NotFound(new
                    {
                        message = "Appointment slot not found."
                    });
                }

                if (slot.SlotDate < GetIndiaToday())
                {
                    await transaction.RollbackAsync();

                    return BadRequest(new
                    {
                        message = "Past appointment slots cannot be booked."
                    });
                }

                if (slot.Status != "Available")
                {
                    await transaction.RollbackAsync();

                    return Conflict(new
                    {
                        message = "This appointment slot is not available."
                    });
                }

                var existingBooking = await _context.Appointments
                    .AnyAsync(a =>
                        a.SlotId == request.SlotId &&
                        a.Status != "Cancelled");

                if (existingBooking)
                {
                    await transaction.RollbackAsync();

                    return Conflict(new
                    {
                        message = "This appointment slot has already been booked."
                    });
                }

                var doctorIsActive = await _context.Users
                    .AnyAsync(u =>
                        u.UserId == slot.DoctorId &&
                        u.Role == 2 &&
                        u.IsActive);

                if (!doctorIsActive)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(new
                    {
                        message = "The selected doctor is inactive."
                    });
                }

                var appointment = new Appointment
                {
                    SlotId = slot.SlotId,
                    PatientId = request.PatientId,
                    BookedByUserId = currentUserId,
                    Status = "Booked",
                    Reason = request.Reason
                };

                slot.Status = "Booked";

                _context.Appointments.Add(appointment);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return CreatedAtAction(
                    nameof(GetAppointmentById),
                    new { id = appointment.AppointmentId },
                    new
                    {
                        message = "Appointment booked successfully.",
                        appointmentId = appointment.AppointmentId,
                        slotId = appointment.SlotId,
                        patientId = appointment.PatientId,
                        doctorId = slot.DoctorId,
                        appointmentDate = slot.SlotDate,
                        startTime = slot.StartTime,
                        endTime = slot.EndTime,
                        status = appointment.Status
                    });
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                return Conflict(new
                {
                    message = "The slot may have been booked by another user. Please refresh availability."
                });
            }
        }

        // =========================================
        // GET: api/appointments
        // Admin / Receptionist: all appointments
        // Doctor: own appointments
        // =========================================

        [HttpGet]
        [Authorize(Roles = "Admin,Doctor,Receptionist")]
        public async Task<IActionResult> GetAppointments(
            [FromQuery] DateOnly? date,
            [FromQuery] int? patientId,
            [FromQuery] string? status)
        {
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (!TryGetCurrentUserId(out int currentUserId))
                return Unauthorized();

            var query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.Patient)
                .Include(a => a.Slot)
                    .ThenInclude(s => s!.Doctor)
                .AsQueryable();

            if (role == "Doctor")
            {
                query = query.Where(a =>
                    a.Slot!.DoctorId == currentUserId);
            }

            if (date.HasValue)
            {
                query = query.Where(a =>
                    a.Slot!.SlotDate == date.Value);
            }

            if (patientId.HasValue)
            {
                query = query.Where(a =>
                    a.PatientId == patientId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(a =>
                    a.Status == status);
            }

            var appointments = await query
                .OrderByDescending(a => a.Slot!.SlotDate)
                .ThenBy(a => a.Slot!.StartTime)
                .ToListAsync();

            return Ok(appointments.Select(ToResponse));
        }

        // =========================================
        // GET: api/appointments/1
        // =========================================

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Doctor,Receptionist")]
        public async Task<IActionResult> GetAppointmentById(int id)
        {
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (!TryGetCurrentUserId(out int currentUserId))
                return Unauthorized();

            var appointment = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Patient)
                .Include(a => a.Slot)
                    .ThenInclude(s => s!.Doctor)
                .FirstOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null)
            {
                return NotFound(new
                {
                    message = "Appointment not found."
                });
            }

            if (role == "Doctor" &&
                appointment.Slot!.DoctorId != currentUserId)
            {
                return Forbid();
            }

            return Ok(ToResponse(appointment));
        }

        // =========================================
        // PATCH: api/appointments/1/cancel
        // =========================================

        [HttpPatch("{id:int}/cancel")]
        [Authorize(Roles = "Admin,Doctor,Receptionist")]
        public async Task<IActionResult> CancelAppointment(
            int id,
            [FromBody] CancelAppointmentRequest request)
        {
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (!TryGetCurrentUserId(out int currentUserId))
                return Unauthorized();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var appointment = await _context.Appointments
                .Include(a => a.Slot)
                .FirstOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null)
            {
                await transaction.RollbackAsync();

                return NotFound(new
                {
                    message = "Appointment not found."
                });
            }

            if (role == "Doctor" &&
                appointment.Slot!.DoctorId != currentUserId)
            {
                await transaction.RollbackAsync();
                return Forbid();
            }

            if (appointment.Status != "Booked")
            {
                await transaction.RollbackAsync();

                return BadRequest(new
                {
                    message = "Only booked appointments can be cancelled."
                });
            }

            appointment.Status = "Cancelled";
            appointment.CancelledAt = DateTime.UtcNow;
            appointment.CancelledByUserId = currentUserId;
            appointment.CancellationReason =
                request.CancellationReason;

            appointment.Slot!.Status = "Available";

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Appointment cancelled successfully.",
                appointmentId = appointment.AppointmentId,
                status = appointment.Status,
                slotStatus = appointment.Slot.Status,
                cancelledAt = appointment.CancelledAt
            });
        }

        // =========================================
        // HELPERS
        // =========================================

        private static AppointmentResponse ToResponse(
            Appointment appointment)
        {
            var slot = appointment.Slot!;
            var patient = appointment.Patient!;

            return new AppointmentResponse
            {
                AppointmentId = appointment.AppointmentId,
                SlotId = appointment.SlotId,
                PatientId = appointment.PatientId,
                PatientNumber = patient.PatientNumber,
                PatientName = patient.FullName,
                PatientMobileNumber = patient.MobileNumber,
                DoctorId = slot.DoctorId,
                DoctorName = slot.Doctor!.FullName,
                AppointmentDate = slot.SlotDate,
                StartTime = slot.StartTime,
                EndTime = slot.EndTime,
                Status = appointment.Status,
                Reason = appointment.Reason,
                BookedAt = appointment.BookedAt,
                CancelledAt = appointment.CancelledAt,
                CancellationReason =
                    appointment.CancellationReason
            };
        }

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
