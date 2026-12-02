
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
    public class EditModel : PageModel
    {
        private readonly UserApiService _userApiService;

        public EditModel(UserApiService userApiService)
        {
            _userApiService = userApiService;
        }

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public UpdateUserRequest Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        public bool IsCurrentUser =>
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                == Id.ToString();

        public async Task<IActionResult> OnGetAsync()
        {
            if (Id <= 0)
            {
                return NotFound();
            }

            try
            {
                var user =
                    await _userApiService.GetUserByIdAsync(Id);

                if (user == null)
                {
                    return NotFound();
                }

                Input = new UpdateUserRequest
                {
                    FullName = user.FullName,
                    Username = user.Username,
                    Role = user.Role
                };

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
                return StatusCode(503);
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503);
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502);
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (Id <= 0)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var result =
                    await _userApiService.UpdateUserAsync(
                        Id,
                        Input);

                if (!result.Success)
                {
                    ErrorMessage = result.Message;
                    return Page();
                }

                // Editing your own account may invalidate your JWT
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
                ErrorMessage =
                    "Unable to update user. Please try again.";

                return Page();
            }
            catch (TaskCanceledException)
            {
                ErrorMessage =
                    "Request timed out. Check the users list " +
                    "before trying again.";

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
