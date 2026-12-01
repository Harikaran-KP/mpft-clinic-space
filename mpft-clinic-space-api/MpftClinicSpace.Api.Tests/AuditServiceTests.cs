using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Dtos;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;
using MpftClinicSpace.Api.Tests.Support;

namespace MpftClinicSpace.Api.Tests;

public class AuditServiceTests
{
    private static AuditLog Row(DateTime utc, AuditAction action = AuditAction.LoginSucceeded, string who = "someone@example.nhs.uk") =>
        new() { TimestampUtc = utc, Action = action, ActorEmail = who };

    [Fact]
    public async Task Record_AddsTheRowOnlyWhenTheCallerSaves()
    {
        using var t = new TestDb();

        t.Audit.Record(AuditAction.LoginFailed, null, "nobody@example.nhs.uk");
        Assert.Equal(0, await t.Db.AuditLogs.AsNoTracking().CountAsync());

        await t.Db.SaveChangesAsync();
        var saved = await t.Db.AuditLogs.AsNoTracking().SingleAsync();
        Assert.Equal(AuditAction.LoginFailed, saved.Action);
        Assert.Null(saved.ActorUserId); // a failed sign-in has no user
        Assert.Equal("nobody@example.nhs.uk", saved.ActorEmail);
    }

    [Fact]
    public async Task Search_FiltersByActionRequestAndUser()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);
        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, null);

        var emails = await t.Audit.SearchAsync(new AuditFilter { Action = AuditAction.EmailSent });
        var forRequest = await t.Audit.SearchAsync(new AuditFilter { RequestId = id });
        // Matching ignores case on SQL Server (its default collation), but SQLite, which these tests use,
        // is case sensitive, so the test uses lower case and does not cover that.
        var byRiley = await t.Audit.SearchAsync(new AuditFilter { Actor = "riley" });
        var nothing = await t.Audit.SearchAsync(new AuditFilter { RequestId = 999 });

        Assert.Equal(1, emails.Total);
        Assert.Equal(3, forRequest.Total); // created, accepted, email sent
        var created = Assert.Single(byRiley.Items);
        Assert.Equal(AuditAction.RequestCreated, created.Action);
        Assert.Equal($"MPFT-CS-{id}", created.Reference);
        Assert.Equal(0, nothing.Total);
        Assert.Empty(nothing.Items);
    }

    [Fact]
    public async Task Search_ReturnsNewestFirst()
    {
        using var t = new TestDb();
        t.Db.AuditLogs.AddRange(Row(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)), Row(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)));
        await t.Db.SaveChangesAsync();

        var page = await t.Audit.SearchAsync(new AuditFilter());

        Assert.Equal(page.Items.OrderByDescending(i => i.Id).Select(i => i.Id), page.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task Search_TotalCanBeLargerThanTheRowsReturned()
    {
        using var t = new TestDb();
        for (var i = 0; i < AuditService.MaxResults + 5; i++)
            t.Db.AuditLogs.Add(Row(DateTime.UtcNow));
        await t.Db.SaveChangesAsync();

        var page = await t.Audit.SearchAsync(new AuditFilter());

        Assert.Equal(AuditService.MaxResults, page.Items.Count);
        Assert.Equal(AuditService.MaxResults + 5, page.Total);
    }

    [Fact]
    public async Task Search_DateRangeUsesUkCalendarDays()
    {
        using var t = new TestDb();
        // In July the UK is one hour ahead of UTC, so the UK day of 1 July runs
        // from 30 June 23:00 UTC to 1 July 23:00 UTC.
        t.Db.AuditLogs.AddRange(
            Row(new DateTime(2026, 6, 30, 22, 30, 0, DateTimeKind.Utc)), // 30 June 23:30 UK: before
            Row(new DateTime(2026, 6, 30, 23, 30, 0, DateTimeKind.Utc)), // 1 July 00:30 UK: inside
            Row(new DateTime(2026, 7, 1, 22, 30, 0, DateTimeKind.Utc)),  // 1 July 23:30 UK: inside
            Row(new DateTime(2026, 7, 1, 23, 30, 0, DateTimeKind.Utc))); // 2 July 00:30 UK: after
        await t.Db.SaveChangesAsync();

        var page = await t.Audit.SearchAsync(new AuditFilter { From = new DateOnly(2026, 7, 1), To = new DateOnly(2026, 7, 1) });

        Assert.Equal(2, page.Total);
    }
}
