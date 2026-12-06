
using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.MVC.Models
{
    public class PatientCreateRequest : IValidatableObject
    {
        [Required(ErrorMessage = "Patient name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = "";

        [Range(1, 4, ErrorMessage = "Select a valid gender.")]
        public byte Gender { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? DateOfBirth { get; set; }

        [Range(0, 130)]
        public short? AgeAtRegistration { get; set; }

        [RegularExpression(
            @"^(A|B|AB|O)[+-]$",
            ErrorMessage = "Select a valid blood group.")]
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
            if (DateOfBirth.HasValue && AgeAtRegistration.HasValue)
            {
                yield return new ValidationResult(
                    "Enter either Date of Birth or Age, not both.",
                    new[]
                    {
                        nameof(DateOfBirth),
                        nameof(AgeAtRegistration)
                    });
            }

            if (!DateOfBirth.HasValue &&
                !AgeAtRegistration.HasValue)
            {
                yield return new ValidationResult(
                    "Date of Birth or Age is required.",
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
                        "Enter a valid Date of Birth.",
                        new[] { nameof(DateOfBirth) });
                }
            }
        }
    }
}
