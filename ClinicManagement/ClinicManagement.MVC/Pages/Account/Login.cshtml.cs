
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ClinicManagement.MVC.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public LoginModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public LoginInput Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public class LoginInput
        {
            [Required]
            public string Username { get; set; } = "";

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; } = "";
        }

        public class ApiLoginResponse
        {
            public string Token { get; set; } = "";
            public DateTime ExpiresAt { get; set; }
            public int UserId { get; set; }
            public string FullName { get; set; } = "";
            public string Username { get; set; } = "";

            public string Role { get; set; } = "";
        }

        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToDashboard();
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
                var client =
                    _httpClientFactory.CreateClient("ClinicAPI");

                var request = new
                {
                    Username = Input.Username,
                    Password = Input.Password
                };

                var response = await client.PostAsJsonAsync(
                    "api/auth/login",
                    request
                );

                if (!response.IsSuccessStatusCode)
                {
                    ErrorMessage = response.StatusCode ==
                        System.Net.HttpStatusCode.Unauthorized
                        ? "Invalid username or password."
                        : "Login failed. Please try again.";

                    return Page();
                }

                var login = await response.Content
                    .ReadFromJsonAsync<ApiLoginResponse>();

                if (login == null ||
                    string.IsNullOrWhiteSpace(login.Token) ||
                    login.ExpiresAt <= DateTime.UtcNow)
                {
                    ErrorMessage = "Invalid login response.";
                    return Page();
                }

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

                // Create the MVC authenticated identity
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
                        login.FullName)
                };

                var identity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme
                );

                var principal = new ClaimsPrincipal(identity);

                var expiresAt = new DateTimeOffset(
                    DateTime.SpecifyKind(
                        login.ExpiresAt,
                        DateTimeKind.Utc));

                var properties = new AuthenticationProperties
                {
                    IsPersistent = false,
                    ExpiresUtc = expiresAt
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    properties
                );

                return roleName switch
                {
                    "Admin" => RedirectToPage("/Admin/Index"),
                    "Doctor" => RedirectToPage("/Doctor/Index"),
                    "Receptionist" =>
                        RedirectToPage("/Receptionist/Index"),
                    _ => RedirectToPage("/Account/Login")
                };
            }
            catch (HttpRequestException)
            {
                ErrorMessage =
                    "Unable to connect to the API. Please try again.";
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
                return RedirectToPage("/Admin/Index");

            if (User.IsInRole("Doctor"))
                return RedirectToPage("/Doctor/Index");

            if (User.IsInRole("Receptionist"))
                return RedirectToPage("/Receptionist/Index");

            return RedirectToPage("/Account/AccessDenied");
        }
    }
}
