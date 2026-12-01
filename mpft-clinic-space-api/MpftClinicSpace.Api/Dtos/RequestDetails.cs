using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Dtos;

public class RequestDetails
{
    public int Id { get; set; }
    public string Reference => RequestService.Reference(Id);
    public string RequesterName { get; set; } = string.Empty;
    public string RequesterEmail { get; set; } = string.Empty;
    public string CostCode { get; set; } = string.Empty;
    public string BudgetHolderName { get; set; } = string.Empty;
    public string BudgetHolderEmail { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Site { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public bool SinkRequired { get; set; }
    public bool ClinicalCouchRequired { get; set; }
    public string? AdditionalRequirements { get; set; }
    public RequestStatus Status { get; set; }
    public string? DecisionReason { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    // Only filled in for admins (D-15).
    public List<AuditEntryResponse> History { get; set; } = [];
}

public class AuditEntryResponse
{
    public DateTime TimestampUtc { get; set; }
    public AuditAction Action { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string? Details { get; set; }
}
