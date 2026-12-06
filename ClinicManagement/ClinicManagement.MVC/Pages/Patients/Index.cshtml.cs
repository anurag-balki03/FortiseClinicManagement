
using System.Net;
using ClinicManagement.MVC.Models;
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages.Patients
{
    [Authorize(Roles = "Admin,Doctor,Receptionist")]
    public class IndexModel : PageModel
    {
        private readonly PatientApiService _patientApiService;

        public IndexModel(PatientApiService patientApiService)
        {
            _patientApiService = patientApiService;
        }

        public List<PatientResponse> Patients { get; set; } = new();

        public int TotalCount { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public int TotalPages =>
            (int)Math.Ceiling((double)TotalCount / PageSize);

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(int page = 1)
        {
            if (page < 1)
                page = 1;

            CurrentPage = page;

            try
            {
                var result = await _patientApiService.GetPatientsAsync(
                    Search,
                    CurrentPage,
                    PageSize);

                if (result.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return await _patientApiService
                        .HandleUnauthorizedAsync(HttpContext);
                }

                if (result.StatusCode == HttpStatusCode.Forbidden)
                {
                    return RedirectToPage("/Account/AccessDenied");
                }

                if (result.StatusCode != HttpStatusCode.OK)
                {
                    ErrorMessage = "Unable to retrieve patients.";
                    return Page();
                }

                Patients = result.Patients ?? new();
                TotalCount = result.TotalCount;

                // Prevent an invalid page from displaying no results
                // when records exist.
                if (TotalCount > 0 && CurrentPage > TotalPages)
                {
                    return RedirectToPage(new
                    {
                        search = Search,
                        page = TotalPages
                    });
                }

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
                ErrorMessage = "The request timed out. Please try again.";
                return Page();
            }
        }
    }
}
