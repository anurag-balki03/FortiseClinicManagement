
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Api.DTOs
{
    public class PatientCreateRequest : IValidatableObject
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = "";

        [Range(1, 4)]
        public byte Gender { get; set; }

        public DateOnly? DateOfBirth { get; set; }

        [Range(0, 130)]
        public short? AgeAtRegistration { get; set; }

        [RegularExpression(
            @"^(A|B|AB|O)[+-]$",
            ErrorMessage = "Invalid blood group.")]
        public string? BloodGroup { get; set; }

        [Required]
        [RegularExpression(
            @"^[0-9]{10}$",
            ErrorMessage = "Enter a valid 10-digit mobile number.")]
        public string MobileNumber { get; set; } = "";

        [RegularExpression(
            @"^[0-9]{10}$",
            ErrorMessage = "Enter a valid alternate mobile number.")]
        public string? AlternateMobileNumber { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(FullName))
            {
                yield return new ValidationResult(
                    "Patient name is required.",
                    new[] { nameof(FullName) });
            }

            if (!DateOfBirth.HasValue &&
                !AgeAtRegistration.HasValue)
            {
                yield return new ValidationResult(
                    "Enter either date of birth or age.",
                    new[]
                    {
                        nameof(DateOfBirth),
                        nameof(AgeAtRegistration)
                    });
            }

            if (DateOfBirth.HasValue &&
                AgeAtRegistration.HasValue)
            {
                yield return new ValidationResult(
                    "Enter date of birth or age, not both.",
                    new[]
                    {
                        nameof(DateOfBirth),
                        nameof(AgeAtRegistration)
                    });
            }

            if (DateOfBirth.HasValue)
            {
                var today = DateOnly.FromDateTime(
                    DateTime.UtcNow.AddHours(5.5));

                if (DateOfBirth.Value > today ||
                    DateOfBirth.Value < today.AddYears(-131))
                {
                    yield return new ValidationResult(
                        "Enter a valid date of birth.",
                        new[] { nameof(DateOfBirth) });
                }
            }
        }
    }
}
