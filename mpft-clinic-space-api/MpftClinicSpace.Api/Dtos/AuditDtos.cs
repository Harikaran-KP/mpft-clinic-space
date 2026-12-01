using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Dtos;

// Optional filters for the audit trail. Dates are UK calendar dates.
public class AuditFilter
{
    public AuditAction? Action { get; set; }
    public string? Actor { get; set; }
    public int? RequestId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public class AuditLogPage
{
    // How many entries match the filters, which can be more than the Items returned.
    public int Total { get; set; }
    public List<AuditLogResponse> Items { get; set; } = [];
}

public class AuditLogResponse
{
    public long Id { get; set; }
    public DateTime TimestampUtc { get; set; }
    public AuditAction Action { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public int? EntityId { get; set; }
    public string? Reference =>
        EntityType == "Request" && EntityId is int id ? RequestService.Reference(id) : null;
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}
