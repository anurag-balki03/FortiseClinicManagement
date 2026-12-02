
using ClinicManagement.Api.Data;
using ClinicManagement.Api.DTOs;
using ClinicManagement.Api.Entities;
using ClinicManagement.API.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClinicManagement.Api.Controllers
{
    [ApiController]
    [Route("api/patients")]
    [Authorize(Roles = "Admin,Doctor,Receptionist")]
    public class PatientsController : ControllerBase
    {
        private readonly ClinicDbContext _context;

        public PatientsController(ClinicDbContext context)
        {
            _context = context;
        }

        // GET: api/patients
        // GET: api/patients?search=Ravi&page=1&pageSize=50
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PatientResponse>>>
            GetPatients(
                [FromQuery] string? search = null,
                [FromQuery] int page = 1,
                [FromQuery] int pageSize = 50)
        {
            if (page < 1 || page > 1000000 ||
                pageSize < 1 || pageSize > 100)
            {
                return BadRequest(new
                {
                    message = "Invalid pagination parameters."
                });
            }

            var query = _context.Patients
                .AsNoTracking()
                .Include(p => p.CreatedByUser)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(p =>
                    p.FullName.Contains(search) ||
                    p.PatientNumber.Contains(search) ||
                    p.MobileNumber.Contains(search));
            }

            var totalCount = await query.CountAsync();

            var patients = await query
                .OrderByDescending(p => p.PatientId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            Response.Headers["X-Total-Count"] =
                totalCount.ToString();

            return Ok(patients.Select(MapPatient));
        }

        // GET: api/patients/1
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PatientResponse>>
            GetPatientById(int id)
        {
            var patient = await _context.Patients
                .AsNoTracking()
                .Include(p => p.CreatedByUser)
                .FirstOrDefaultAsync(p => p.PatientId == id);

            if (patient == null)
            {
                return NotFound(new
                {
                    message = "Patient not found."
                });
            }

            return Ok(MapPatient(patient));
        }

        // POST: api/patients
        [HttpPost]
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<ActionResult<PatientResponse>>
            CreatePatient(
                [FromBody] PatientCreateRequest request)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized();
            }

            var patient = new Patient
            {
                FullName = request.FullName.Trim(),

                Gender = request.Gender,

                DateOfBirth = request.DateOfBirth,

                AgeAtRegistration =
                    request.AgeAtRegistration,

                BloodGroup = Clean(request.BloodGroup),

                MobileNumber = request.MobileNumber.Trim(),

                AlternateMobileNumber =
                    Clean(request.AlternateMobileNumber),

                Address = Clean(request.Address),

                CreatedByUserId = currentUserId,

                CreatedAt = DateTime.UtcNow
            };

            _context.Patients.Add(patient);

            await _context.SaveChangesAsync();

            await _context.Entry(patient)
                .Reference(p => p.CreatedByUser)
                .LoadAsync();

            return CreatedAtAction(
                nameof(GetPatientById),
                new { id = patient.PatientId },
                MapPatient(patient));
        }

        // PUT: api/patients/1
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> UpdatePatient(
            int id,
            [FromBody] PatientUpdateRequest request)
        {
            if (!TryGetCurrentUserId(out var currentUserId))
            {
                return Unauthorized();
            }

            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientId == id);

            if (patient == null)
            {
                return NotFound(new
                {
                    message = "Patient not found."
                });
            }

            patient.FullName = request.FullName.Trim();

            patient.Gender = request.Gender;

            patient.DateOfBirth = request.DateOfBirth;

            patient.AgeAtRegistration =
                request.AgeAtRegistration;

            patient.BloodGroup = Clean(request.BloodGroup);

            patient.MobileNumber =
                request.MobileNumber.Trim();

            patient.AlternateMobileNumber =
                Clean(request.AlternateMobileNumber);

            patient.Address = Clean(request.Address);

            patient.UpdatedByUserId = currentUserId;

            patient.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Patient updated successfully."
            });
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value,
                out userId);
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        private static PatientResponse MapPatient(Patient p)
        {
            var today = DateOnly.FromDateTime(
                DateTime.UtcNow.AddHours(5.5));

            int? age = null;

            if (p.DateOfBirth.HasValue)
            {
                var dob = p.DateOfBirth.Value;

                age = today.Year - dob.Year;

                if (dob.AddYears(age.Value) > today)
                {
                    age--;
                }
            }
            else if (p.AgeAtRegistration.HasValue)
            {
                var registered = DateOnly.FromDateTime(
                    p.CreatedAt.AddHours(5.5));

                var elapsedYears =
                    today.Year - registered.Year;

                if (registered.AddYears(elapsedYears) > today)
                {
                    elapsedYears--;
                }

                age = p.AgeAtRegistration.Value +
                    Math.Max(0, elapsedYears);
            }

            return new PatientResponse
            {
                PatientId = p.PatientId,

                PatientNumber = p.PatientNumber,

                FullName = p.FullName,

                Gender = p.Gender,

                GenderName = p.Gender switch
                {
                    1 => "Male",
                    2 => "Female",
                    3 => "Other",
                    4 => "Not specified",
                    _ => "Unknown"
                },

                DateOfBirth = p.DateOfBirth,

                AgeAtRegistration = p.AgeAtRegistration,

                Age = age,

                IsAgeEstimated = !p.DateOfBirth.HasValue,

                BloodGroup = p.BloodGroup,

                MobileNumber = p.MobileNumber,

                AlternateMobileNumber =
                    p.AlternateMobileNumber,

                Address = p.Address,

                CreatedByUserId = p.CreatedByUserId,

                CreatedByName =
                    p.CreatedByUser?.FullName ?? "",

                CreatedAt = p.CreatedAt,

                UpdatedByUserId = p.UpdatedByUserId,

                UpdatedAt = p.UpdatedAt
            };
        }
    }
}
