
using System.Text;
using ClinicManagement.Api.Data;
using ClinicManagement.Api.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ======================================
// 1. Controllers and Swagger
// ======================================

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token without the Bearer prefix."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ======================================
// 2. SQL Server Database
// ======================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is missing."
    );
}

builder.Services.AddDbContext<ClinicDbContext>(options =>
    options.UseSqlServer(connectionString)
);

// ======================================
// 3. Password Hashing
// ======================================

builder.Services.AddScoped<
    IPasswordHasher<User>,
    PasswordHasher<User>
>();

// ======================================
// 4. JWT Configuration
// ======================================

var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException(
        "JWT signing key is missing. Configure Jwt:Key using User Secrets."
    );
}

byte[] signingKeyBytes;

try
{
    signingKeyBytes = Convert.FromBase64String(jwtKey);
}
catch (FormatException)
{
    throw new InvalidOperationException(
        "Jwt:Key must be a valid Base64 string."
    );
}

if (signingKeyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 bytes."
    );
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException(
        "JWT issuer or audience configuration is missing."
    );
}

// ======================================
// 5. JWT Authentication
// ======================================

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = true;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey =
                    new SymmetricSecurityKey(signingKeyBytes),

                ClockSkew = TimeSpan.Zero
            };
    });

// ======================================
// 6. Role-Based Authorization
// ======================================

builder.Services.AddAuthorization(options =>
{
    // Admin only
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin"));

    // Doctor only
    options.AddPolicy("DoctorOnly", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Doctor"));

    // Receptionist only
    options.AddPolicy("ReceptionistOnly", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Receptionist"));

    // Admin or Doctor
    options.AddPolicy("AdminOrDoctor", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin", "Doctor"));

    // Admin or Receptionist
    options.AddPolicy("AdminOrReceptionist", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin", "Receptionist"));
});

// ======================================
// 7. Build Application
// ======================================

var app = builder.Build();

// ======================================
// 8. Swagger
// ======================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ======================================
// 9. Middleware
// ======================================

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
