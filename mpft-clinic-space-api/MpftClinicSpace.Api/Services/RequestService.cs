using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Data;
using MpftClinicSpace.Api.Dtos;
using MpftClinicSpace.Api.Entities;

namespace MpftClinicSpace.Api.Services;

public enum DecisionResult
{
    Done,
    NotFound,
    AlreadyDecided
}

public class RequestService(AppDbContext db, AuditService audit, DecisionEmailService decisionEmails)
{
    private static readonly TimeZoneInfo London = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    public static DateTime ToUkTime(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, London);

    // The request number shown to users, e.g. 7 -> "MPFT-CS-7". Not stored.
    public static string Reference(int id) => $"MPFT-CS-{id}";

    // Checks the rules the form attributes cannot express. Returns field name -> message.
    public static Dictionary<string, string> Validate(DateTime startLocal, DateTime endLocal, DateTime nowUtc)
    {
        var errors = new Dictionary<string, string>();

        // A time skipped by the spring clock change cannot be converted, so check for it first.
        if (IsSkippedUkTime(startLocal))
            errors["Start"] = SkippedTimeMessage;
        else if (UkToUtc(startLocal) < nowUtc)
            errors["Start"] = "Start date and time must not be in the past.";

        if (IsSkippedUkTime(endLocal))
            errors["End"] = SkippedTimeMessage;
        else if (endLocal <= startLocal)
            errors["End"] = "End date and time must be after the start.";

        return errors;
    }

    private const string SkippedTimeMessage = "That time does not exist, because the clocks go forward then. Choose a different time.";

    // In spring the UK clocks jump from 01:00 to 02:00, so times such as 01:30 never happen.
    public static bool IsSkippedUkTime(DateTime localTime) =>
        London.IsInvalidTime(DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified));

    // Returns the new request's Id, or the validation errors.
    public async Task<(int? Id, Dictionary<string, string> Errors)> CreateAsync(
        int requesterId, string requesterEmail, CreateSpaceRequest dto)
    {
        var errors = Validate(dto.Start!.Value, dto.End!.Value, DateTime.UtcNow);

        if (!await db.Buildings.AnyAsync(b => b.Id == dto.BuildingId))
            errors["BuildingId"] = "Select a building.";

        if (errors.Count > 0)
            return (null, errors);

        var now = DateTime.UtcNow;
        var request = new ClinicSpaceRequest
        {
            RequesterId = requesterId,
            BuildingId = dto.BuildingId!.Value,
            CostCode = dto.CostCode.Trim(),
            BudgetHolderName = dto.BudgetHolderName.Trim(),
            BudgetHolderEmail = dto.BudgetHolderEmail.Trim(),
            StartUtc = UkToUtc(dto.Start.Value),
            EndUtc = UkToUtc(dto.End.Value),
            SinkRequired = dto.SinkRequired!.Value,
            ClinicalCouchRequired = dto.ClinicalCouchRequired!.Value,
            AdditionalRequirements = string.IsNullOrWhiteSpace(dto.AdditionalRequirements)
                ? null
                : dto.AdditionalRequirements.Trim(),
            Status = RequestStatus.Submitted,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        // The request and its audit row are saved together, or not at all.
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Requests.Add(request);
        await db.SaveChangesAsync(); // gives the request its Id
        audit.Record(AuditAction.RequestCreated, requesterId, requesterEmail,
            "Request", request.Id, "Terms and Conditions accepted");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return (request.Id, errors);
    }

    // Admins get every request; requesters get only their own. Newest first.
    public async Task<List<RequestListItem>> ListAsync(int userId, bool isAdmin)
    {
        var query = db.Requests.AsQueryable();
        if (!isAdmin)
            query = query.Where(r => r.RequesterId == userId);

        return await query
            .OrderByDescending(r => r.CreatedUtc)
            .Select(r => new RequestListItem
            {
                Id = r.Id,
                RequesterName = r.Requester.FullName,
                Region = r.Building.Site.Region.Name,
                Site = r.Building.Site.Name,
                Building = r.Building.Name,
                StartUtc = r.StartUtc,
                EndUtc = r.EndUtc,
                Status = r.Status,
                CreatedUtc = r.CreatedUtc
            })
            .ToListAsync();
    }

    // Details null and Forbidden false means "not found".
    public async Task<(RequestDetails? Details, bool Forbidden)> GetAsync(
        int id, int userId, string email, bool isAdmin)
    {
        var request = await db.Requests
            .Include(r => r.Requester)
            .Include(r => r.Building).ThenInclude(b => b.Site).ThenInclude(s => s.Region)
            .SingleOrDefaultAsync(r => r.Id == id);

        if (request is null)
            return (null, false);

        // A requester may only open their own requests.
        if (!isAdmin && request.RequesterId != userId)
        {
            audit.Record(AuditAction.AccessDenied, userId, email, "Request", id,
                "Tried to open another user's request");
            await db.SaveChangesAsync();
            return (null, true);
        }

        var history = new List<AuditEntryResponse>();
        if (isAdmin)
        {
            audit.Record(AuditAction.RequestViewed, userId, email, "Request", id);
            await db.SaveChangesAsync();

            history = await db.AuditLogs
                .Where(a => a.EntityType == "Request" && a.EntityId == id)
                .OrderBy(a => a.TimestampUtc)
                .Select(a => new AuditEntryResponse
                {
                    TimestampUtc = a.TimestampUtc,
                    Action = a.Action,
                    ActorEmail = a.ActorEmail,
                    Details = a.Details
                })
                .ToListAsync();
        }

        return (new RequestDetails
        {
            Id = request.Id,
            RequesterName = request.Requester.FullName,
            RequesterEmail = request.Requester.Email,
            CostCode = request.CostCode,
            BudgetHolderName = request.BudgetHolderName,
            BudgetHolderEmail = request.BudgetHolderEmail,
            Region = request.Building.Site.Region.Name,
            Site = request.Building.Site.Name,
            Building = request.Building.Name,
            StartUtc = request.StartUtc,
            EndUtc = request.EndUtc,
            SinkRequired = request.SinkRequired,
            ClinicalCouchRequired = request.ClinicalCouchRequired,
            AdditionalRequirements = request.AdditionalRequirements,
            Status = request.Status,
            DecisionReason = request.DecisionReason,
            CreatedUtc = request.CreatedUtc,
            UpdatedUtc = request.UpdatedUtc,
            History = history
        }, false);
    }

    // Accepts or rejects a request that is still Submitted. A decision is final (D-07).
    public async Task<DecisionResult> DecideAsync(
        int id, int adminId, string adminEmail, RequestStatus decision, string? reason)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        var now = DateTime.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync();

        // One statement checks the status and changes it, so two admins cannot both succeed (M-09).
        var rowsChanged = await db.Requests
            .Where(r => r.Id == id && r.Status == RequestStatus.Submitted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, decision)
                .SetProperty(r => r.DecisionReason, reason)
                .SetProperty(r => r.UpdatedUtc, now));

        if (rowsChanged == 0)
        {
            return await db.Requests.AnyAsync(r => r.Id == id)
                ? DecisionResult.AlreadyDecided
                : DecisionResult.NotFound;
        }

        var action = decision == RequestStatus.Accepted ? AuditAction.RequestAccepted : AuditAction.RequestRejected;
        audit.Record(action, adminId, adminEmail, "Request", id, reason);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        await decisionEmails.SendAsync(id);

        return DecisionResult.Done;
    }

    // Times from the form are UK local time; the database stores UTC.
    // In autumn the 01:00 to 02:00 hour happens twice; the later (standard time) reading is used.
    public static DateTime UkToUtc(DateTime localTime) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified), London);
}
