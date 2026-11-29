
using System.Net;
using ClinicManagement.MVC.Models;
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages.Admin.Users
{
    [Authorize(Roles = "Admin")]
    public class IndexModel : PageModel
    {
        private readonly UserApiService _userApiService;

        public IndexModel(UserApiService userApiService)
        {
            _userApiService = userApiService;
        }

        public List<UserResponse> Users { get; set; } = new();

        public string? ErrorMessage { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        public int TotalUsers => Users.Count;

        public int ActiveUsers =>
            Users.Count(u => u.IsActive);

        public int TotalDoctors =>
            Users.Count(u => u.Role == 2);

        public int TotalReceptionists =>
            Users.Count(u => u.Role == 3);

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                Users = await _userApiService.GetUsersAsync();

                return Page();
            }
            catch (UnauthorizedAccessException)
            {
                return await RedirectToLoginAsync();
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return await RedirectToLoginAsync();
            }
            catch (HttpRequestException ex)
                when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return RedirectToPage("/Account/AccessDenied");
            }
            catch (HttpRequestException)
            {
                ErrorMessage =
                    "Unable to retrieve users from the API.";

                return Page();
            }
            catch (TaskCanceledException)
            {
                ErrorMessage = "The API request timed out.";

                return Page();
            }
            catch (System.Text.Json.JsonException)
            {
                ErrorMessage = "Unexpected response from the API.";

                return Page();
            }
        }

        private async Task<IActionResult> RedirectToLoginAsync()
        {
            HttpContext.Session.Clear();

            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToPage("/Account/Login");
        }
    }
}
