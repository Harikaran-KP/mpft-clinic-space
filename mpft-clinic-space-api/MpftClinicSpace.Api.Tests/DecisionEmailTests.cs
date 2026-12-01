using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Tests.Support;

namespace MpftClinicSpace.Api.Tests;

public class DecisionEmailTests
{
    [Fact]
    public async Task Accepting_EmailsTheRequester_AndRecordsEmailSentBySystem()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, "Room is free");

        var email = Assert.Single(t.Email.Sent);
        Assert.Equal(TestDb.RileyEmail, email.To);
        Assert.Equal($"Clinical space request MPFT-CS-{id} accepted", email.Subject);
        Assert.Contains("accepted", email.Body);
        Assert.Contains("Alder House", email.Body);
        Assert.Contains("Room is free", email.Body);

        var audit = await t.Db.AuditLogs.SingleAsync(a => a.Action == AuditAction.EmailSent);
        Assert.Null(audit.ActorUserId);
        Assert.Equal("system", audit.ActorEmail);
        Assert.Equal(id, audit.EntityId);
    }

    [Fact]
    public async Task Rejecting_SaysRejectedInTheSubjectAndBody()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Rejected, null);

        var email = Assert.Single(t.Email.Sent);
        Assert.EndsWith("rejected", email.Subject);
        Assert.Contains("rejected", email.Body);
        Assert.DoesNotContain("Reason given", email.Body); // no reason was typed
    }

    [Fact]
    public async Task WithATestRecipient_EmailGoesThereAndNamesTheIntendedPerson()
    {
        using var t = new TestDb(new() { ["Email:TestRecipient"] = "tester@example.com" });
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, null);

        var email = Assert.Single(t.Email.Sent);
        Assert.Equal("tester@example.com", email.To);
        Assert.Contains("Test mode", email.Body);
        Assert.Contains(TestDb.RileyEmail, email.Body);

        var audit = await t.Db.AuditLogs.SingleAsync(a => a.Action == AuditAction.EmailSent);
        Assert.Contains("tester@example.com", audit.Details);
    }

    [Fact]
    public async Task WhenSendingFails_TheDecisionStandsAndEmailFailedIsRecorded()
    {
        using var t = new TestDb();
        t.Email.FailWith = new InvalidOperationException("SMTP is down");
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Accepted, null);

        Assert.Equal(RequestStatus.Accepted, (await t.Db.Requests.AsNoTracking().SingleAsync()).Status);
        var failed = await t.Db.AuditLogs.SingleAsync(a => a.Action == AuditAction.EmailFailed);
        Assert.Equal("system", failed.ActorEmail);
        Assert.Contains("SMTP is down", failed.Details);
        Assert.DoesNotContain(t.Db.AuditLogs, a => a.Action == AuditAction.EmailSent);
    }

    [Fact]
    public async Task TextTypedByPeople_IsHtmlEncodedInTheEmail()
    {
        using var t = new TestDb();
        var id = await t.CreateRequestAsync(t.RileyId, TestDb.RileyEmail);

        await t.Requests.DecideAsync(id, t.PatId, TestDb.PatEmail, RequestStatus.Rejected, "<script>alert(1)</script> & <b>bold</b>");

        var body = Assert.Single(t.Email.Sent).Body;
        Assert.DoesNotContain("<script>", body);
        Assert.DoesNotContain("<b>bold</b>", body);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", body);
    }
}
