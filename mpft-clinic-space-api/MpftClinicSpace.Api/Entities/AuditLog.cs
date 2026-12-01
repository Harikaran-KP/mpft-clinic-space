namespace MpftClinicSpace.Api.Entities;

public class AuditLog
{
    public long Id { get; set; }
    public DateTime TimestampUtc { get; set; }

    // Null for failed logins and for the system (e.g. sending email).
    public int? ActorUserId { get; set; }
    // The email of the user, the email typed on a failed login, or "system".
    public string ActorEmail { get; set; } = string.Empty;

    public AuditAction Action { get; set; }
    public string? EntityType { get; set; }
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }

    public User? ActorUser { get; set; }
}
