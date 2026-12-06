
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// 1. Razor Pages and role-based access
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");

    options.Conventions.AuthorizeFolder("/Doctor", "DoctorOnly");

    options.Conventions.AuthorizeFolder(
        "/Receptionist", "ReceptionistOnly");
});

// 2. Cookie authentication
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.Name = "ClinicManagement.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        options.SlidingExpiration = false;


        options.Events.OnValidatePrincipal = async context =>
        {
            var session = context.HttpContext.Session;

            var token = session.GetString("AccessToken");

            var sessionUserId = session.GetString("UserId");

            var currentUserId = context.Principal?
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            async Task RejectSessionAsync()
            {
                session.Clear();

                context.RejectPrincipal();

                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }

            if (string.IsNullOrWhiteSpace(token) ||
                string.IsNullOrWhiteSpace(currentUserId) ||
                sessionUserId != currentUserId)
            {
                await RejectSessionAsync();
                return;
            }

            var factory = context.HttpContext.RequestServices
                .GetRequiredService<IHttpClientFactory>();

            using var client = factory.CreateClient("ClinicAPI");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            try
            {
                using var response =
                    await client.GetAsync("api/auth/me");

                if (!response.IsSuccessStatusCode)
                {
                    await RejectSessionAsync();
                }
            }
            catch (HttpRequestException)
            {
                await RejectSessionAsync();
            }
            catch (TaskCanceledException)
            {
                await RejectSessionAsync();
            }
        };

    });

// 3. Role-based authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly",
        policy => policy.RequireRole("Admin"));

    options.AddPolicy("DoctorOnly",
        policy => policy.RequireRole("Doctor"));

    options.AddPolicy("ReceptionistOnly",
        policy => policy.RequireRole("Receptionist"));
});

// 4. Server-side session storage
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);

    options.Cookie.Name = "ClinicManagement.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddHttpContextAccessor();

// 5. API configuration
var apiBaseUrl =
    builder.Configuration["ApiSettings:BaseUrl"];

if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
    !Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri) ||
    apiUri.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException(
        "Configure a valid HTTPS ApiSettings:BaseUrl.");
}

builder.Services.AddHttpClient("ClinicAPI", client =>
{
    client.BaseAddress = apiUri;
    client.Timeout = TimeSpan.FromSeconds(30);
});

// 6. Register services
builder.Services.AddScoped<AuthApiService>();
builder.Services.AddScoped<UserApiService>();
builder.Services.AddScoped<PatientApiService>();

var app = builder.Build();

// 7. Error handling
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 8. Middleware
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();