using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Data;
using MpftClinicSpace.Api.Entities;

namespace MpftClinicSpace.Api.Services;

// Emails the requester when their request is accepted or rejected.
public class DecisionEmailService(
    AppDbContext db, AuditService audit, IEmailSender sender, IConfiguration config)
{
    public async Task SendAsync(int requestId)
    {
        // AsNoTracking: always read what is saved in the database, never a copy this
        // DbContext loaded earlier (which could still show the status before the decision).
        var request = await db.Requests
            .AsNoTracking()
            .Include(r => r.Requester)
            .Include(r => r.Building).ThenInclude(b => b.Site)
            .SingleAsync(r => r.Id == requestId);

        var outcome = request.Status == RequestStatus.Accepted ? "accepted" : "rejected";
        var subject = $"Clinical space request {RequestService.Reference(request.Id)} {outcome}";

        // In test mode every email goes to one test address instead of the requester.
        var testRecipient = config["Email:TestRecipient"];
        var redirected = !string.IsNullOrWhiteSpace(testRecipient);
        var to = redirected ? testRecipient! : request.Requester.Email;

        var body = DecisionEmailTemplate.Build(request, redirected ? request.Requester.Email : null);

        // The decision is already saved. A failed email must not undo it, so just record the failure.
        try
        {
            await sender.SendAsync(to, subject, body);
            audit.Record(AuditAction.EmailSent, null, "system", "Request", requestId, $"To {to}: {subject}");
        }
        catch (Exception ex)
        {
            audit.Record(AuditAction.EmailFailed, null, "system", "Request", requestId, $"To {to}: {ex.Message}");
        }

        await db.SaveChangesAsync();
    }
}
