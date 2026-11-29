
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using ClinicManagement.MVC.Models;

namespace ClinicManagement.MVC.Services
{
    public class UserApiService
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserApiService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
        }

        // Create an authenticated API client
        private HttpClient CreateAuthenticatedClient()
        {
            var context = _httpContextAccessor.HttpContext;

            if (context == null ||
                context.User.Identity?.IsAuthenticated != true)
            {
                throw new UnauthorizedAccessException(
                    "User is not authenticated.");
            }

            var token = context.Session.GetString("AccessToken");

            var sessionUserId =
                context.Session.GetString("UserId");

            var currentUserId = context.User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(token) ||
                string.IsNullOrWhiteSpace(currentUserId) ||
                sessionUserId != currentUserId)
            {
                throw new UnauthorizedAccessException(
                    "Session expired. Please log in again.");
            }

            var client =
                _httpClientFactory.CreateClient("ClinicAPI");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            return client;
        }

        // GET: api/users
        public async Task<List<UserResponse>> GetUsersAsync()
        {
            using var client = CreateAuthenticatedClient();

            using var response =
                await client.GetAsync("api/users");

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<List<UserResponse>>()
                ?? new List<UserResponse>();
        }

        // GET: api/users/{id}
        public async Task<UserResponse?> GetUserByIdAsync(int id)
        {
            using var client = CreateAuthenticatedClient();

            using var response =
                await client.GetAsync($"api/users/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<UserResponse>();
        }

        // POST: api/users
        public async Task<(bool Success, string Message)>
            CreateUserAsync(CreateUserRequest request)
        {
            using var client = CreateAuthenticatedClient();

            using var response = await client.PostAsJsonAsync(
                "api/users",
                request);

            if (response.IsSuccessStatusCode)
            {
                return (true, "User created successfully.");
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                return (false, "Username already exists.");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                return (false,
                    "Invalid user details. Please check your input.");
            }

            // Throw for unauthorized, forbidden or server errors
            response.EnsureSuccessStatusCode();

            return (false, "Unable to create user.");
        }
    }
}
