
using System.Net;
using ClinicManagement.MVC.Models;
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages.Patients
{
    [Authorize(Roles = "Admin,Receptionist")]
    public class EditModel : PageModel
    {
        private readonly PatientApiService _patientApiService;

        public EditModel(PatientApiService patientApiService)
        {
            _patientApiService = patientApiService;
        }

        public int PatientId { get; set; }

        public string PatientNumber { get; set; } = "";

        [BindProperty]
        public PatientUpdateRequest Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            if (id <= 0)
                return NotFound();

            try
            {
                var result = await _patientApiService
                    .GetPatientByIdAsync(id);

                if (result.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return await _patientApiService
                        .HandleUnauthorizedAsync(HttpContext);
                }

                if (result.StatusCode == HttpStatusCode.Forbidden)
                {
                    return RedirectToPage("/Account/AccessDenied");
                }

                if (result.StatusCode == HttpStatusCode.NotFound)
                    return NotFound();

                if (result.StatusCode != HttpStatusCode.OK ||
                    result.Patient == null)
                {
                    ErrorMessage = "Unable to retrieve patient details.";
                    return Page();
                }

                var patient = result.Patient;

                PatientId = patient.PatientId;
                PatientNumber = patient.PatientNumber;

                Input = new PatientUpdateRequest
                {
                    FullName = patient.FullName,
                    Gender = patient.Gender,
                    DateOfBirth = patient.DateOfBirth,
                    AgeAtRegistration = patient.AgeAtRegistration,
                    BloodGroup = patient.BloodGroup,
                    MobileNumber = patient.MobileNumber,
                    AlternateMobileNumber =
                        patient.AlternateMobileNumber,
                    Address = patient.Address
                };

                return Page();
            }
            catch (UnauthorizedAccessException)
            {
                return await _patientApiService
                    .HandleUnauthorizedAsync(HttpContext);
            }
            catch (HttpRequestException)
            {
                ErrorMessage = "Unable to connect to the clinic API.";
                return Page();
            }
            catch (TaskCanceledException)
            {
                ErrorMessage = "The request timed out.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            if (id <= 0)
                return NotFound();

            PatientId = id;

            // Retrieve the immutable patient number for display.
            try
            {
                var existing = await _patientApiService
                    .GetPatientByIdAsync(id);

                if (existing.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return await _patientApiService
                        .HandleUnauthorizedAsync(HttpContext);
                }

                if (existing.StatusCode == HttpStatusCode.NotFound)
                    return NotFound();

                if (existing.StatusCode == HttpStatusCode.Forbidden)
                {
                    return RedirectToPage("/Account/AccessDenied");
                }

                if (existing.StatusCode != HttpStatusCode.OK ||
                    existing.Patient == null)
                {
                    ErrorMessage = "Unable to retrieve patient details.";
                    return Page();
                }

                PatientNumber = existing.Patient.PatientNumber;
            }
            catch (UnauthorizedAccessException)
            {
                return await _patientApiService
                    .HandleUnauthorizedAsync(HttpContext);
            }
            catch (HttpRequestException)
            {
                ErrorMessage = "Unable to connect to the clinic API.";
                return Page();
            }
            catch (TaskCanceledException)
            {
                ErrorMessage = "The request timed out.";
                return Page();
            }

            if (!ModelState.IsValid)
                return Page();

            try
            {
                var status = await _patientApiService
                    .UpdatePatientAsync(id, Input);

                if (status == HttpStatusCode.Unauthorized)
                {
                    return await _patientApiService
                        .HandleUnauthorizedAsync(HttpContext);
                }

                if (status == HttpStatusCode.Forbidden)
                {
                    return RedirectToPage("/Account/AccessDenied");
                }

                if (status == HttpStatusCode.NotFound)
                    return NotFound();

                if (status == HttpStatusCode.OK)
                {
                    TempData["SuccessMessage"] =
                        "Patient details updated successfully.";

                    return RedirectToPage(
                        "/Patients/Details",
                        new { id });
                }

                ErrorMessage =
                    "Unable to update patient details. Please verify the information.";

                return Page();
            }
            catch (UnauthorizedAccessException)
            {
                return await _patientApiService
                    .HandleUnauthorizedAsync(HttpContext);
            }
            catch (HttpRequestException)
            {
                ErrorMessage = "Unable to connect to the clinic API.";
                return Page();
            }
            catch (TaskCanceledException)
            {
                ErrorMessage = "The request timed out.";
                return Page();
            }
        }
    }
}
