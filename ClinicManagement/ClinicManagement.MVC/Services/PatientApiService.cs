
using ClinicManagement.MVC.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;

namespace ClinicManagement.MVC.Services
{
    public class PatientApiService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PatientApiService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
        }

        private HttpClient CreateAuthenticatedClient()
        {
            var context = _httpContextAccessor.HttpContext;

            if (context == null ||
                context.User.Identity?.IsAuthenticated != true)
            {
                throw new UnauthorizedAccessException();
            }

            var token = context.Session.GetString("AccessToken");

            var sessionUserId = context.Session.GetString("UserId");

            var currentUserId = context.User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(token) ||
                string.IsNullOrWhiteSpace(currentUserId) ||
                sessionUserId != currentUserId)
            {
                throw new UnauthorizedAccessException();
            }

            var client = _httpClientFactory.CreateClient("ClinicAPI");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            return client;
        }

        public async Task<(List<PatientResponse>? Patients,
            int TotalCount, HttpStatusCode StatusCode)>
            GetPatientsAsync(
                string? search,
                int page,
                int pageSize)
        {
            using var client = CreateAuthenticatedClient();

            var url =
                $"api/patients?page={page}&pageSize={pageSize}";

            if (!string.IsNullOrWhiteSpace(search))
            {
                url += "&search=" +
                    Uri.EscapeDataString(search.Trim());
            }

            using var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                return (null, 0, response.StatusCode);
            }

            var patients =
                await response.Content.ReadFromJsonAsync<
                    List<PatientResponse>>();

            var totalCount = 0;

            if (response.Headers.TryGetValues(
                "X-Total-Count", out var values))
            {
                int.TryParse(values.FirstOrDefault(),
                    out totalCount);
            }

            return (
                patients ?? new List<PatientResponse>(),
                totalCount,
                response.StatusCode
            );
        }

        public async Task<(PatientResponse? Patient,
            HttpStatusCode StatusCode)>
            GetPatientByIdAsync(int id)
        {
            using var client = CreateAuthenticatedClient();

            using var response =
                await client.GetAsync($"api/patients/{id}");

            if (!response.IsSuccessStatusCode)
            {
                return (null, response.StatusCode);
            }

            var patient =
                await response.Content.ReadFromJsonAsync<
                    PatientResponse>();

            return (patient, response.StatusCode);
        }

        public async Task<HttpStatusCode> CreatePatientAsync(
            PatientCreateRequest request)
        {
            using var client = CreateAuthenticatedClient();

            using var response =
                await client.PostAsJsonAsync(
                    "api/patients", request);

            return response.StatusCode;
        }

        public async Task<HttpStatusCode> UpdatePatientAsync(
            int id,
            PatientUpdateRequest request)
        {
            using var client = CreateAuthenticatedClient();

            using var response =
                await client.PutAsJsonAsync(
                    $"api/patients/{id}", request);

            return response.StatusCode;
        }

        public async Task<IActionResult> HandleUnauthorizedAsync(
            Microsoft.AspNetCore.Http.HttpContext context)
        {
            context.Session.Clear();

            await context.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return new Microsoft.AspNetCore.Mvc.RedirectToPageResult(
                "/Account/Login");
        }
    }
}
