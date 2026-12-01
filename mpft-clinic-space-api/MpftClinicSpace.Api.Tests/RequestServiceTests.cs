using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;
using MpftClinicSpace.Api.Tests.Support;

namespace MpftClinicSpace.Api.Tests;

public class RequestServiceTests
{
    // ---- creating a request ----

    [Fact]
    public async Task Create_ValidForm_SavesSubmittedRequestInUtcAndAuditsIt()
    {
        using var t = new TestDb();
        var form = t.ValidForm();

        var (id, errors) = await t.Requests.CreateAsync(t.RileyId, TestDb.RileyEmail, form);

        Assert.NotNull(id);
        Assert.Empty(errors);

        var saved = await t.Db.Requests.SingleAsync();
        Assert.Equal(RequestStatus.Submitted, saved.Status);
        Assert.Equal(t.RileyId, saved.RequesterId);
        Assert.Equal(RequestService.UkToUtc(form.Start!.Value), saved.StartUtc);
        Assert.Equal(RequestService.UkToUtc(form.End!.Value), saved.EndUtc);

        var audit = await t.Db.AuditLogs.SingleAsync();
        Assert.Equal(AuditAction.RequestCreated, audit.Action);
        Assert.Equal(TestDb.RileyEmail, audit.ActorEmail);
        Assert.Equal("Request", audit.EntityType);
        Assert.Equal(id, audit.EntityId);
    }

    // The expected times are written out by hand, not worked out with the code being tested:
    // UK time is one hour ahead of UTC in summer and the same as UTC in winter.
    [Theory]
    [InlineData(7, 9, 11)]  // July: 10:00 and 12:00 UK are 09:00 and 11:00 UTC
    [InlineData(1, 10, 12)] // January: 10:00 and 12:00 UK are 10:00 and 12:00 UTC
    public async Task Create_StoresUkTimesAsUtc_InSummerAndWinter(int month, int startHourUtc, int endHourUtc)
    {
        using var t = new TestDb();
        var now = DateTime.UtcNow;
        var year = new DateTime(now.Year, month, 15) > now.AddDays(1) ? now.Year : now.Year + 1; // the next one, in the future
        var form = t.ValidForm();
        form.Start = new DateTime(year, month, 15, 10, 0, 0);
        form.End = form.Start.Value.AddHours(2);

        await t.Requests.CreateAsync(t.RileyId, TestDb.RileyEmail, form);

        var saved = await t.Db.Requests.AsNoTracking().SingleAsync();
        Assert.Equal(new DateTime(year, month, 15, startHourUtc, 0, 0), saved.StartUtc);
        Assert.Equal(new DateTime(year, month, 15, endHourUtc, 0, 0), saved.EndUtc);
    }

    [Fact]
    public async Task Create_AtATimeSkippedWhenTheClocksGoForward_IsRefusedWithoutCrashing()
    {
        using var t = new TestDb();
        var form = t.ValidForm();
        form.Start = TestDb.NextClocksForwardDay().AddHours(1).AddMinutes(30); // 01:30 UK, which never happens
        form.End = form.Start.Value.AddHours(2);

        var (id, errors) = await t.Requests.CreateAsync(t.RileyId, TestDb.RileyEmail, form);

        Assert.Null(id);
        Assert.Contains("does not exist", errors["Start"]);
        Assert.Empty(t.Db.Requests);
    }

    [Fact]
    public async Task Create_StartInThePast_SavesNothing()
    {
        using var t = new TestDb();
        var form = t.ValidForm();
        form.Start = RequestService.ToUkTime(DateTime.UtcNow.AddDays(-1));
        form.End = form.Start.Value.AddHours(2);

        var (id, errors) = await t.Requests.CreateAsync(t.RileyId, TestDb.RileyEmail, form);

        Assert.Null(id);
        Assert.Contains("Start", errors.Keys);
        Assert.Empty(t.Db.Requests);
        Assert.Empty(t.Db.AuditLogs);
    }

    [Fact]
    public async Task Create_EndBeforeStart_ReturnsEndError()
    {
        using var t = new TestDb();
        var form = t.ValidForm();
        form.End = form.Start!.Value.AddHours(-1);

        var (id, errors) = await t.Requests.CreateAsync(t.RileyId, TestDb.RileyEmail, form);

        Assert.Null(id);
        Assert.Contains("End", errors.Keys);
    }

    [Fact]
    public async Task Create_UnknownBuilding_ReturnsBuildingError()
    {
        using var t = new TestDb();
        var form = t.ValidForm();
        form.BuildingId = 9999;

        var (id, errors) = await t.Requests.CreateAsync(t.RileyId, TestDb.RileyEmail, form);

        Assert.Null(id);
        Assert.Contains("BuildingId", errors.Keys);
        Assert.Empty(t.Db.Requests);
    }

    [Fact]
    public async Task Create_TrimsTextAndStoresBlankNotesAsNull()
    {
        using var t = new TestDb();
        var form = t.ValidForm();
        form.CostCode = "  CC-9  ";
        form.AdditionalRequirements = "   ";

        await t.Requests.CreateAsync(t.RileyId, TestDb.RileyEmail, form);

        var saved = await t.Db.Requests.SingleAsync();
        Assert.Equal("CC-9", saved.CostCode);
        Assert.Null(saved.AdditionalRequirements);
    }

    // ---- deciding a request ----

    [Fact]
    public async Task Decide_Accept_ChangesStatusSavesReasonAndAuditsIt()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);
        // Make the request look an hour old, so a decision that forgets to update UpdatedUtc shows up.
        await t.Db.Requests.ExecuteUpdateAsync(s => s.SetProperty(r => r.UpdatedUtc, DateTime.UtcNow.AddHours(-1)));

        var result = await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, "Room is free");

        Assert.Equal(DecisionResult.Done, result);
        var saved = await t.Db.Requests.AsNoTracking().SingleAsync();
        Assert.Equal(RequestStatus.Accepted, saved.Status);
        Assert.Equal("Room is free", saved.DecisionReason);
        Assert.True(saved.UpdatedUtc > DateTime.UtcNow.AddMinutes(-1), "UpdatedUtc should be the time of the decision");

        var audit = await t.Db.AuditLogs.SingleAsync(a => a.Action == AuditAction.RequestAccepted);
        Assert.Equal(t.PatId, audit.ActorUserId);
        Assert.Equal(TestDb.PatEmail, audit.ActorEmail);
        Assert.Equal(id, audit.EntityId);
        Assert.Equal("Room is free", audit.Details);
    }

    [Fact]
    public async Task Decide_Reject_ChangesStatusAndAuditsRejection()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        var result = await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Rejected, "No sink free");

        Assert.Equal(DecisionResult.Done, result);
        Assert.Equal(RequestStatus.Rejected, (await t.Db.Requests.AsNoTracking().SingleAsync()).Status);
        Assert.Single(t.Db.AuditLogs, a => a.Action == AuditAction.RequestRejected);
    }

    [Fact]
    public async Task Decide_BlankReason_IsStoredAsNull()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, "   ");

        Assert.Null((await t.Db.Requests.AsNoTracking().SingleAsync()).DecisionReason);
    }

    [Fact]
    public async Task Decide_SecondDecision_IsRefusedAndKeepsTheFirst()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);
        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, "First");

        var second = await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Rejected, "Second");

        Assert.Equal(DecisionResult.AlreadyDecided, second);
        var saved = await t.Db.Requests.AsNoTracking().SingleAsync();
        Assert.Equal(RequestStatus.Accepted, saved.Status);
        Assert.Equal("First", saved.DecisionReason);
        Assert.Single(t.Db.AuditLogs, a => a.Action == AuditAction.RequestAccepted);
        Assert.DoesNotContain(t.Db.AuditLogs, a => a.Action == AuditAction.RequestRejected);
        Assert.Single(t.Email.Sent); // only the first decision sends an email
    }

    [Fact]
    public async Task Decide_UnknownRequest_ReturnsNotFound()
    {
        using var t = new TestDb();

        var result = await t.Requests.DecideAsync(999, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, null);

        Assert.Equal(DecisionResult.NotFound, result);
        Assert.Empty(t.Db.AuditLogs);
        Assert.Empty(t.Email.Sent);
    }

    // ---- listing ----

    [Fact]
    public async Task List_RequesterSeesOnlyOwnRequests_AdminSeesAll()
    {
        using var t = new TestDb();
        await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);
        await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);
        await t.CreateRequestAsync(t.AlexId, TestDb.AlexEmail);

        var rileys = await t.Requests.ListAsync(t.RileyId, isAdmin: false);
        var alexs = await t.Requests.ListAsync(t.AlexId, isAdmin: false);
        var admins = await t.Requests.ListAsync(t.PatId, isAdmin: true);

        Assert.Equal(2, rileys.Count);
        Assert.All(rileys, r => Assert.Equal("Riley Green", r.RequesterName));
        Assert.Single(alexs);
        Assert.Equal(3, admins.Count);
    }

    // ---- opening one request ----

    [Fact]
    public async Task Get_OwnRequest_ReturnsDetailsWithoutHistoryAndNoViewAudit()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        var (details, forbidden) = await t.Requests.GetAsync(id, t.RileyId, TestDb.RileyEmail, isAdmin: false);

        Assert.False(forbidden);
        Assert.NotNull(details);
        Assert.Equal("MPFT-CS-" + id, details.Reference);
        Assert.Equal("Alder House", details.Building);
        Assert.Equal("Staffordshire", details.Region);
        Assert.Empty(details.History);
        Assert.DoesNotContain(t.Db.AuditLogs, a => a.Action == AuditAction.RequestViewed);
    }

    [Fact]
    public async Task Get_AnotherUsersRequest_IsForbiddenAndAuditedOnce()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        var (details, forbidden) = await t.Requests.GetAsync(id, t.AlexId, TestDb.AlexEmail, isAdmin: false);

        Assert.Null(details);
        Assert.True(forbidden);
        var denied = await t.Db.AuditLogs.SingleAsync(a => a.Action == AuditAction.AccessDenied);
        Assert.Equal(TestDb.AlexEmail, denied.ActorEmail);
        Assert.Equal(id, denied.EntityId);
    }

    [Fact]
    public async Task Get_AsAdmin_ReturnsHistoryAndAuditsTheView()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        var (details, forbidden) = await t.Requests.GetAsync(id, t.PatId, TestDb.PatEmail, isAdmin: true);

        Assert.False(forbidden);
        Assert.NotNull(details);
        Assert.Contains(details.History, h => h.Action == AuditAction.RequestCreated);
        Assert.Contains(details.History, h => h.Action == AuditAction.RequestViewed && h.ActorEmail == TestDb.PatEmail);
        Assert.Single(t.Db.AuditLogs, a => a.Action == AuditAction.RequestViewed);
    }

    [Fact]
    public async Task Get_UnknownRequest_IsNotFoundAndNotForbidden()
    {
        using var t = new TestDb();

        var (details, forbidden) = await t.Requests.GetAsync(999, t.RileyId, TestDb.RileyEmail, isAdmin: false);

        Assert.Null(details);
        Assert.False(forbidden);
    }
}
