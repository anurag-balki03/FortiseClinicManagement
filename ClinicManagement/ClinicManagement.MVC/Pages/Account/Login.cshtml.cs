
using System.Security.Claims;
using ClinicManagement.MVC.Models;
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly AuthApiService _authApiService;

        public LoginModel(AuthApiService authApiService)
        {
            _authApiService = authApiService;
        }

        [BindProperty]
        public LoginRequest Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var token = HttpContext.Session
                    .GetString("AccessToken");

                var sessionUserId = HttpContext.Session
                    .GetString("UserId");

                var currentUserId = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                if (!string.IsNullOrWhiteSpace(token) &&
                    sessionUserId == currentUserId)
                {
                    return RedirectToDashboard();
                }

                // Cookie exists but API session is missing
                HttpContext.Session.Clear();

                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                // Call authentication API
                var login = await _authApiService.LoginAsync(Input);

                if (login == null)
                {
                    ErrorMessage = "Invalid username or password.";
                    return Page();
                }

                if (string.IsNullOrWhiteSpace(login.Token) ||
                    login.ExpiresAt <= DateTimeOffset.UtcNow ||
                    login.UserId <= 0 ||
                    string.IsNullOrWhiteSpace(login.Username))
                {
                    ErrorMessage = "Invalid login response.";
                    return Page();
                }

                // Validate role
                string roleName = login.Role switch
                {
                    "Admin" => "Admin",
                    "Doctor" => "Doctor",
                    "Receptionist" => "Receptionist",
                    _ => ""
                };

                if (string.IsNullOrEmpty(roleName))
                {
                    ErrorMessage = "Invalid user role.";
                    return Page();
                }

                // Clear any previous session data
                HttpContext.Session.Clear();

                // Store JWT on the server
                HttpContext.Session.SetString(
                    "AccessToken",
                    login.Token);

                HttpContext.Session.SetString(
                    "UserId",
                    login.UserId.ToString());

                // Create authentication claims
                var claims = new List<Claim>
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        login.UserId.ToString()),

                    new Claim(
                        ClaimTypes.Name,
                        login.Username),

                    new Claim(
                        ClaimTypes.Role,
                        roleName),

                    new Claim(
                        "FullName",
                        login.FullName ?? "")
                };

                var identity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme);

                var principal = new ClaimsPrincipal(identity);

                var properties = new AuthenticationProperties
                {
                    IsPersistent = false,
                    ExpiresUtc = login.ExpiresAt,
                    AllowRefresh = false
                };

                // Create authentication cookie
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    properties);

                // Redirect to role-specific dashboard
                return roleName switch
                {
                    "Admin" =>
                        RedirectToPage("/Admin/Index"),

                    "Doctor" =>
                        RedirectToPage("/Doctor/Index"),

                    "Receptionist" =>
                        RedirectToPage("/Receptionist/Index"),

                    _ =>
                        RedirectToPage("/Account/AccessDenied")
                };
            }
            catch (HttpRequestException)
            {
                ErrorMessage =
                    "Unable to complete login. Please try again.";

                return Page();
            }
            catch (TaskCanceledException)
            {
                ErrorMessage = "Login request timed out.";
                return Page();
            }
            catch (System.Text.Json.JsonException)
            {
                ErrorMessage = "Unexpected response from the API.";
                return Page();
            }
        }

        private IActionResult RedirectToDashboard()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToPage("/Admin/Index");
            }

            if (User.IsInRole("Doctor"))
            {
                return RedirectToPage("/Doctor/Index");
            }

            if (User.IsInRole("Receptionist"))
            {
                return RedirectToPage("/Receptionist/Index");
            }

            return RedirectToPage("/Account/AccessDenied");
        }
    }
}
