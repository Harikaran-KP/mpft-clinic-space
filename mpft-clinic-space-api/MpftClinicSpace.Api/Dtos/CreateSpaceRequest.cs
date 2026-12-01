using System.ComponentModel.DataAnnotations;

namespace MpftClinicSpace.Api.Dtos;

public class CreateSpaceRequest
{
    [Required, MaxLength(50)]
    public string CostCode { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string BudgetHolderName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string BudgetHolderEmail { get; set; } = string.Empty;

    [Required]
    public int? BuildingId { get; set; }

    // UK local date and time, e.g. "2026-12-15T09:00". The server converts it to UTC.
    [Required]
    public DateTime? Start { get; set; }

    [Required]
    public DateTime? End { get; set; }

    // Nullable and required, so a missing answer is refused instead of quietly becoming "No".
    [Required(ErrorMessage = "Select yes if a sink is required.")]
    public bool? SinkRequired { get; set; }

    [Required(ErrorMessage = "Select yes if a clinical couch is required.")]
    public bool? ClinicalCouchRequired { get; set; }

    [MaxLength(1000)]
    public string? AdditionalRequirements { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the Terms and Conditions.")]
    public bool TermsAccepted { get; set; }
}
