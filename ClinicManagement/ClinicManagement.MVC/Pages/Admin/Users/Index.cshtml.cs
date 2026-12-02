
using System.Net;
using System.Security.Claims;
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

        [TempData]
        public string? StatusErrorMessage { get; set; }

        public int TotalUsers => Users.Count;

        public int ActiveUsers =>
            Users.Count(u => u.IsActive);

        public int InactiveUsers =>
            Users.Count(u => !u.IsActive);

        public int TotalDoctors =>
            Users.Count(u => u.Role == 2);

        public int TotalReceptionists =>
            Users.Count(u => u.Role == 3);

        public int CurrentUserId
        {
            get
            {
                var value = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                return int.TryParse(value, out var id)
                    ? id
                    : 0;
            }
        }

        // Load all users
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
                ErrorMessage =
                    "Unexpected response from the API.";

                return Page();
            }
        }

        // Activate or deactivate a user
        public async Task<IActionResult> OnPostUpdateStatusAsync(
            int id,
            bool? isActive)
        {
            if (id <= 0 || !isActive.HasValue ||
                !ModelState.IsValid)
            {
                StatusErrorMessage = "Invalid status request.";

                return RedirectToPage("/Admin/Users/Index");
            }

            // Prevent Admin from deactivating their own account
            if (id == CurrentUserId && !isActive.Value)
            {
                StatusErrorMessage =
                    "You cannot deactivate your own account.";

                return RedirectToPage("/Admin/Users/Index");
            }

            try
            {
                var result =
                    await _userApiService.UpdateUserStatusAsync(
                        id,
                        isActive.Value);

                if (result.Success)
                {
                    SuccessMessage = result.Message;
                }
                else
                {
                    StatusErrorMessage = result.Message;
                }

                return RedirectToPage("/Admin/Users/Index");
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
                StatusErrorMessage =
                    "Unable to update account status.";

                return RedirectToPage("/Admin/Users/Index");
            }
            catch (TaskCanceledException)
            {
                StatusErrorMessage =
                    "Request timed out. Check the current status.";

                return RedirectToPage("/Admin/Users/Index");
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
