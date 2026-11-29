
using ClinicManagement.MVC.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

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
