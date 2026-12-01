using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Data;
using MpftClinicSpace.Api.Dtos;
using MpftClinicSpace.Api.Entities;

namespace MpftClinicSpace.Api.Services;

public class AuditService(AppDbContext db, IHttpContextAccessor httpContextAccessor)
{
    public const int MaxResults = 200;

    // The newest matching entries (at most MaxResults) and the total number that match.
    public async Task<AuditLogPage> SearchAsync(AuditFilter filter)
    {
        var query = db.AuditLogs.AsQueryable();

        if (filter.Action is not null)
            query = query.Where(a => a.Action == filter.Action);
        if (!string.IsNullOrWhiteSpace(filter.Actor))
            query = query.Where(a => a.ActorEmail.Contains(filter.Actor.Trim()));
        if (filter.RequestId is not null)
            query = query.Where(a => a.EntityType == "Request" && a.EntityId == filter.RequestId);
        if (filter.From is not null)
        {
            var fromUtc = RequestService.UkToUtc(filter.From.Value.ToDateTime(TimeOnly.MinValue));
            query = query.Where(a => a.TimestampUtc >= fromUtc);
        }
        if (filter.To is not null)
        {
            // "To" includes the whole of that day.
            var beforeUtc = RequestService.UkToUtc(filter.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
            query = query.Where(a => a.TimestampUtc < beforeUtc);
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.Id)
            .Take(MaxResults)
            .Select(a => new AuditLogResponse
            {
                Id = a.Id,
                TimestampUtc = a.TimestampUtc,
                Action = a.Action,
                ActorEmail = a.ActorEmail,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Details = a.Details,
                IpAddress = a.IpAddress
            })
            .ToListAsync();

        return new AuditLogPage { Total = total, Items = items };
    }

    // Adds an audit row to the current DbContext but does NOT save it.
    // The caller saves, so the audit row is written in the same save as the change it records.
    public void Record(AuditAction action, int? actorUserId, string actorEmail,
        string? entityType = null, int? entityId = null, string? details = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            TimestampUtc = DateTime.UtcNow,
            ActorUserId = actorUserId,
            ActorEmail = actorEmail,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            IpAddress = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString()
        });
    }
}
