
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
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
                ?? throw new JsonException(
                    "The API returned an empty users response.");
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

            return await HandleResponseAsync(
                response,
                "User created successfully.");
        }

        // PUT: api/users/{id}
        public async Task<(bool Success, string Message)>
            UpdateUserAsync(
                int id,
                UpdateUserRequest request)
        {
            using var client = CreateAuthenticatedClient();

            using var response = await client.PutAsJsonAsync(
                $"api/users/{id}",
                request);

            return await HandleResponseAsync(
                response,
                "User updated successfully.");
        }

        // PATCH: api/users/{id}/status
        public async Task<(bool Success, string Message)>
            UpdateUserStatusAsync(
                int id,
                bool isActive)
        {
            using var client = CreateAuthenticatedClient();

            var request = new UpdateUserStatusRequest
            {
                IsActive = isActive
            };

            using var response = await client.PatchAsJsonAsync(
                $"api/users/{id}/status",
                request);

            return await HandleResponseAsync(
                response,
                isActive
                    ? "User activated successfully."
                    : "User deactivated successfully.");
        }

        // PUT: api/users/{id}/password
        public async Task<(bool Success, string Message)>
            ResetPasswordAsync(
                int id,
                ResetPasswordRequest request)
        {
            using var client = CreateAuthenticatedClient();

            using var response = await client.PutAsJsonAsync(
                $"api/users/{id}/password",
                request);

            return await HandleResponseAsync(
                response,
                "Password reset successfully.");
        }

        // Common API response handler
        private static async Task<(bool Success, string Message)>
            HandleResponseAsync(
                HttpResponseMessage response,
                string successMessage)
        {
            if (response.IsSuccessStatusCode)
            {
                return (true, successMessage);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (false, "User not found.");
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                return (false, "Username already exists.");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await ReadErrorMessageAsync(
                    response);

                return (
                    false,
                    message ??
                    "Invalid user details. Please check your input."
                );
            }

            // Throw for 401, 403 and unexpected server errors
            response.EnsureSuccessStatusCode();

            return (false, "Unable to complete the request.");
        }

        // Read safe validation messages returned by the API
        private static async Task<string?> ReadErrorMessageAsync(
            HttpResponseMessage response)
        {
            try
            {
                var content =
                    await response.Content.ReadAsStringAsync();

                using var document = JsonDocument.Parse(content);

                if (document.RootElement.ValueKind ==
                    JsonValueKind.Object &&
                    document.RootElement.TryGetProperty(
                        "message",
                        out var message) &&
                    message.ValueKind == JsonValueKind.String)
                {
                    return message.GetString();
                }
            }
            catch (JsonException)
            {
                // Use the default error message
            }

            return null;
        }
    }
}
