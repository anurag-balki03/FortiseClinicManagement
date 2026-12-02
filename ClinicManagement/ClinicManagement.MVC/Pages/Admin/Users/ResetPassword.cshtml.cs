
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
    public class ResetPasswordModel : PageModel
    {
        private readonly UserApiService _userApiService;

        public ResetPasswordModel(
            UserApiService userApiService)
        {
            _userApiService = userApiService;
        }

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public ResetPasswordRequest Input { get; set; } = new();

        public string FullName { get; set; } = "";

        public string Username { get; set; } = "";

        public string? ErrorMessage { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        public bool IsCurrentUser =>
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                == Id.ToString();

        public async Task<IActionResult> OnGetAsync()
        {
            return await ProcessRequestAsync(false);
        }

        public async Task<IActionResult> OnPostAsync()
        {
            return await ProcessRequestAsync(true);
        }

        private async Task<IActionResult> ProcessRequestAsync(
            bool resetPassword)
        {
            if (Id <= 0)
            {
                return NotFound();
            }

            try
            {
                // Retrieve account details from the API
                var user =
                    await _userApiService.GetUserByIdAsync(Id);

                if (user == null)
                {
                    return NotFound();
                }

                FullName = user.FullName;
                Username = user.Username;

                if (!resetPassword || !ModelState.IsValid)
                {
                    return Page();
                }

                var result =
                    await _userApiService.ResetPasswordAsync(
                        Id,
                        Input);

                if (!result.Success)
                {
                    ErrorMessage = result.Message;
                    return Page();
                }

                // Resetting your own password invalidates your JWT
                if (IsCurrentUser)
                {
                    return await RedirectToLoginAsync();
                }

                SuccessMessage = result.Message;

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
                if (string.IsNullOrEmpty(Username))
                {
                    return StatusCode(503);
                }

                ErrorMessage =
                    "Unable to reset password. Please try again.";

                return Page();
            }
            catch (TaskCanceledException)
            {
                if (string.IsNullOrEmpty(Username))
                {
                    return StatusCode(503);
                }

                ErrorMessage =
                    "Request timed out. Verify the account " +
                    "before trying again.";

                return Page();
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502);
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
