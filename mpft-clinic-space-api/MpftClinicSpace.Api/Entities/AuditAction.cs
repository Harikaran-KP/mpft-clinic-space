namespace MpftClinicSpace.Api.Entities;

public enum AuditAction
{
    LoginSucceeded,
    LoginFailed,
    RequestCreated,
    RequestViewed,
    RequestAccepted,
    RequestRejected,
    AccessDenied,
    EmailSent,
    EmailFailed
}
