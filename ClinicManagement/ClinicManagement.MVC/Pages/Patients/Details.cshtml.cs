
using System.Net;
using ClinicManagement.MVC.Models;
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages.Patients
{
    [Authorize(Roles = "Admin,Doctor,Receptionist")]
    public class DetailsModel : PageModel
    {
        private readonly PatientApiService _patientApiService;

        public DetailsModel(PatientApiService patientApiService)
        {
            _patientApiService = patientApiService;
        }

        public PatientResponse? Patient { get; set; }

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

                if (result.StatusCode != HttpStatusCode.OK)
                {
                    ErrorMessage = "Unable to retrieve patient details.";
                    return Page();
                }

                Patient = result.Patient;

                if (Patient == null)
                    return NotFound();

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
