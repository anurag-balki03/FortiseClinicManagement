
using System.Net;
using System.Net.Http.Json;
using ClinicManagement.MVC.Models;

namespace ClinicManagement.MVC.Services
{
    public class AuthApiService
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AuthApiService(
            IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<LoginResponse?> LoginAsync(
            LoginRequest request)
        {
            var client =
                _httpClientFactory.CreateClient("ClinicAPI");

            using var response = await client.PostAsJsonAsync(
                "api/auth/login",
                request
            );

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<LoginResponse>();
        }
    }
}
