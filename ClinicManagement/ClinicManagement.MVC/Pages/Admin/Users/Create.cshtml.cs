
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
    public class CreateModel : PageModel
    {
        private readonly UserApiService _userApiService;

        public CreateModel(UserApiService userApiService)
        {
            _userApiService = userApiService;
        }

        [BindProperty]
        public CreateUserRequest Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var result =
                    await _userApiService.CreateUserAsync(Input);

                if (!result.Success)
                {
                    ErrorMessage = result.Message;

                    return Page();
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
                    "Unable to create user. Please try again.";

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
