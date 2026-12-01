namespace MpftClinicSpace.Api.Entities;

public class ClinicSpaceRequest
{
    public int Id { get; set; }

    public int RequesterId { get; set; }
    public int BuildingId { get; set; }

    public string CostCode { get; set; } = string.Empty;
    public string BudgetHolderName { get; set; } = string.Empty;
    public string BudgetHolderEmail { get; set; } = string.Empty;

    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }

    public bool SinkRequired { get; set; }
    public bool ClinicalCouchRequired { get; set; }
    public string? AdditionalRequirements { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Submitted;
    public string? DecisionReason { get; set; }

    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public User Requester { get; set; } = null!;
    public Building Building { get; set; } = null!;
}
