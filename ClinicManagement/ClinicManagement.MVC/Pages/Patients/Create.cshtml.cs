
using System.Net;
using ClinicManagement.MVC.Models;
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages.Patients
{
    [Authorize(Roles = "Admin,Receptionist")]
    public class CreateModel : PageModel
    {
        private readonly PatientApiService _patientApiService;

        public CreateModel(PatientApiService patientApiService)
        {
            _patientApiService = patientApiService;
        }

        [BindProperty]
        public PatientCreateRequest Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            try
            {
                var status = await _patientApiService
                    .CreatePatientAsync(Input);

                if (status == HttpStatusCode.Unauthorized)
                {
                    return await _patientApiService
                        .HandleUnauthorizedAsync(HttpContext);
                }

                if (status == HttpStatusCode.Forbidden)
                {
                    return RedirectToPage("/Account/AccessDenied");
                }

                if (status == HttpStatusCode.Created)
                {
                    TempData["SuccessMessage"] =
                        "Patient registered successfully.";

                    return RedirectToPage("/Patients/Index");
                }

                if (status == HttpStatusCode.BadRequest)
                {
                    ErrorMessage =
                        "Invalid patient information. Please verify the entered details.";

                    return Page();
                }

                ErrorMessage =
                    "Unable to register patient. Please try again.";

                return Page();
            }
            catch (UnauthorizedAccessException)
            {
                return await _patientApiService
                    .HandleUnauthorizedAsync(HttpContext);
            }
            catch (HttpRequestException)
            {
                ErrorMessage =
                    "Unable to connect to the clinic API.";

                return Page();
            }
            catch (TaskCanceledException)
            {
                ErrorMessage =
                    "The request timed out. Please try again.";

                return Page();
            }
        }
    }
}
