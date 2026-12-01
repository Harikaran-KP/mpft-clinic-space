using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;
using MpftClinicSpace.Api.Tests.Support;

namespace MpftClinicSpace.Api.Tests;

// Runs the real app in memory and talks to it over HTTP, as the browser does.
public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Like the web app, every client sends the header that the API demands on calls that change data.
    private HttpClient NewClient()
    {
        var client = NewClientWithoutCsrfHeader();
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return client;
    }

    private HttpClient NewClientWithoutCsrfHeader() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    private async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = NewClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private Task<HttpClient> RileyAsync() => SignInAsync(TestDb.RileyEmail, ApiFactory.RequesterPassword);
    private Task<HttpClient> AlexAsync() => SignInAsync(TestDb.AlexEmail, ApiFactory.RequesterPassword);
    private Task<HttpClient> PatAsync() => SignInAsync(TestDb.PatEmail, ApiFactory.AdminPassword);

    private object ValidForm()
    {
        var start = RequestService.ToUkTime(DateTime.UtcNow.AddDays(10)).Date.AddHours(10);
        return new
        {
            costCode = "CC-1001",
            budgetHolderName = "Dana Reed",
            budgetHolderEmail = "dana.reed@example.nhs.uk",
            buildingId = factory.BuildingId(),
            start = start.ToString("yyyy-MM-ddTHH:mm"),
            end = start.AddHours(2).ToString("yyyy-MM-ddTHH:mm"),
            sinkRequired = true,
            clinicalCouchRequired = false,
            termsAccepted = true
        };
    }

    private static async Task<JsonElement> JsonOf(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<int> CreateRequestAsync(HttpClient requester)
    {
        var response = await requester.PostAsJsonAsync("/api/requests", ValidForm());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await JsonOf(response)).GetProperty("id").GetInt32();
    }

    // ---- not signed in ----

    [Theory]
    [InlineData("/api/auth/me")]
    [InlineData("/api/locations")]
    [InlineData("/api/requests")]
    [InlineData("/api/requests/1")]
    [InlineData("/api/audit")]
    public async Task WhenNotSignedIn_ProtectedEndpointsReturn401(string url)
    {
        var response = await NewClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Weak on its own, and honest about it: creating a request has two guards (signed in, and the
    // Requester role) that both answer 401 here, so this fails only if BOTH are removed. Each guard is
    // checked separately by the cases above and by Admin_CannotCreateARequest.
    [Fact]
    public async Task WhenNotSignedIn_CreatingARequestReturns401()
    {
        var response = await NewClient().PostAsJsonAsync("/api/requests", ValidForm());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---- cross-site request forgery ----

    [Fact]
    public async Task ACallThatChangesData_WithoutTheCustomHeader_IsRefused()
    {
        var client = await RileyAsync();
        var forged = NewClientWithoutCsrfHeader();
        // Same cookie as the signed-in client, as a forged request from another site would carry.
        var cookie = (await client.PostAsJsonAsync("/api/auth/login", new { email = TestDb.RileyEmail, password = ApiFactory.RequesterPassword }))
            .Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        forged.DefaultRequestHeaders.Add("Cookie", cookie);

        var before = (await client.GetFromJsonAsync<JsonElement>("/api/requests")).GetArrayLength();

        var response = await forged.PostAsJsonAsync("/api/requests", ValidForm());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var after = (await client.GetFromJsonAsync<JsonElement>("/api/requests")).GetArrayLength();
        Assert.Equal(before, after); // nothing was created
    }

    [Fact]
    public async Task SigningIn_WithoutTheCustomHeader_IsRefused()
    {
        var response = await NewClientWithoutCsrfHeader().PostAsJsonAsync("/api/auth/login",
            new { email = TestDb.RileyEmail, password = ApiFactory.RequesterPassword });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AReadOnlyCall_WithoutTheCustomHeader_StillWorks()
    {
        var client = await RileyAsync();
        var readOnly = NewClientWithoutCsrfHeader();
        var cookie = (await client.PostAsJsonAsync("/api/auth/login", new { email = TestDb.RileyEmail, password = ApiFactory.RequesterPassword }))
            .Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        readOnly.DefaultRequestHeaders.Add("Cookie", cookie);

        var response = await readOnly.GetAsync("/api/requests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---- signing in ----

    [Fact]
    public async Task Login_WithTheRightPassword_ReturnsTheUserAndAnHttpOnlyStrictCookie()
    {
        var response = await NewClient().PostAsJsonAsync("/api/auth/login",
            new { email = TestDb.RileyEmail, password = ApiFactory.RequesterPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await JsonOf(response);
        Assert.Equal("Riley Green", user.GetProperty("fullName").GetString());
        Assert.Equal("Requester", user.GetProperty("role").GetString());
        Assert.False(user.TryGetProperty("passwordHash", out _)); // never sent to the browser

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Fact]
    public async Task Login_WithAWrongPasswordOrUnknownEmail_GivesTheSameMessageAndAuditsTheFailure()
    {
        var failedBefore = factory.CountAudit(AuditAction.LoginFailed);

        var wrongPassword = await NewClient().PostAsJsonAsync("/api/auth/login",
            new { email = TestDb.RileyEmail, password = "wrong" });
        var unknownEmail = await NewClient().PostAsJsonAsync("/api/auth/login",
            new { email = "nobody@example.nhs.uk", password = "whatever" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknownEmail.Content.ReadAsStringAsync());
        Assert.Equal(failedBefore + 2, factory.CountAudit(AuditAction.LoginFailed));
    }

    [Fact]
    public async Task Login_WithoutAPassword_Returns400()
    {
        var response = await NewClient().PostAsJsonAsync("/api/auth/login", new { email = TestDb.RileyEmail });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SignedInUser_CanSeeTheirDetails_AndLoggingOutEndsTheSession()
    {
        var riley = await RileyAsync();

        var me = await JsonOf(await riley.GetAsync("/api/auth/me"));
        Assert.Equal(TestDb.RileyEmail, me.GetProperty("email").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await riley.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await riley.GetAsync("/api/auth/me")).StatusCode);
    }

    // ---- who may do what ----

    [Fact]
    public async Task Requester_CannotDecideARequestOrReadTheAuditTrail_AndEachDenialIsAuditedOnce()
    {
        var riley = await RileyAsync();
        var id = await CreateRequestAsync(riley);
        var deniedBefore = factory.CountAudit(AuditAction.AccessDenied);

        var decide = await riley.PostAsJsonAsync($"/api/requests/{id}/decision", new { decision = "Accepted" });
        var audit = await riley.GetAsync("/api/audit");

        Assert.Equal(HttpStatusCode.Forbidden, decide.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, audit.StatusCode);
        Assert.Equal(deniedBefore + 2, factory.CountAudit(AuditAction.AccessDenied));

        // ...and the request is unchanged.
        var details = await JsonOf(await riley.GetAsync($"/api/requests/{id}"));
        Assert.Equal("Submitted", details.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Admin_CannotCreateARequest()
    {
        var pat = await PatAsync();

        var response = await pat.PostAsJsonAsync("/api/requests", ValidForm());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Requester_CannotOpenAnotherUsersRequest_AndTheDenialIsAuditedOnce()
    {
        var id = await CreateRequestAsync(await RileyAsync());
        var alex = await AlexAsync();
        var deniedBefore = factory.CountAudit(AuditAction.AccessDenied);

        var response = await alex.GetAsync($"/api/requests/{id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(deniedBefore + 1, factory.CountAudit(AuditAction.AccessDenied));
    }

    [Fact]
    public async Task OpeningARequestThatDoesNotExist_Returns404()
    {
        var response = await (await RileyAsync()).GetAsync("/api/requests/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Requester_SeesOnlyOwnRequests_AdminSeesThemAll()
    {
        var riley = await RileyAsync();
        var alex = await AlexAsync();
        var rileysId = await CreateRequestAsync(riley);
        var alexsId = await CreateRequestAsync(alex);

        var rileysList = (await JsonOf(await riley.GetAsync("/api/requests"))).EnumerateArray().Select(r => r.GetProperty("id").GetInt32()).ToList();
        var adminsList = (await JsonOf(await (await PatAsync()).GetAsync("/api/requests"))).EnumerateArray().Select(r => r.GetProperty("id").GetInt32()).ToList();

        Assert.Contains(rileysId, rileysList);
        Assert.DoesNotContain(alexsId, rileysList);
        Assert.Contains(rileysId, adminsList);
        Assert.Contains(alexsId, adminsList);
    }

    // ---- validation ----

    [Fact]
    public async Task CreatingARequest_WithMissingFields_Returns400NamingEachField()
    {
        var riley = await RileyAsync();

        var response = await riley.PostAsJsonAsync("/api/requests", new
        {
            costCode = "",
            budgetHolderName = "",
            budgetHolderEmail = "not-an-email",
            buildingId = factory.BuildingId(),
            start = "2030-01-01T10:00",
            end = "2030-01-01T12:00",
            termsAccepted = false
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await JsonOf(response)).GetProperty("errors");
        // This form also leaves out both Yes/No answers, so those are named too.
        foreach (var field in new[] { "CostCode", "BudgetHolderName", "BudgetHolderEmail", "TermsAccepted", "SinkRequired", "ClinicalCouchRequired" })
            Assert.True(errors.TryGetProperty(field, out _), $"expected an error for {field}");
    }

    [Fact]
    public async Task CreatingARequest_WithoutTheYesNoAnswers_IsRefusedAndNotQuietlySavedAsNo()
    {
        var riley = await RileyAsync();
        var requestsBefore = (await JsonOf(await riley.GetAsync("/api/requests"))).GetArrayLength();

        // A valid form, with the two Yes/No answers taken out (as an API client might leave them out).
        var form = JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(ValidForm()))!;
        form.Remove("sinkRequired");
        form.Remove("clinicalCouchRequired");
        var response = await riley.PostAsJsonAsync("/api/requests", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await JsonOf(response)).GetProperty("errors");
        Assert.Equal("Select yes if a sink is required.", errors.GetProperty("SinkRequired")[0].GetString());
        Assert.Equal("Select yes if a clinical couch is required.", errors.GetProperty("ClinicalCouchRequired")[0].GetString());
        Assert.Equal(requestsBefore, (await JsonOf(await riley.GetAsync("/api/requests"))).GetArrayLength());
    }

    [Fact]
    public async Task CreatingARequest_AnsweringNoToBoth_IsAcceptedAndSavedAsNo()
    {
        var riley = await RileyAsync();
        var form = JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(ValidForm()))!;
        form["sinkRequired"] = false;
        form["clinicalCouchRequired"] = false;

        var created = await riley.PostAsJsonAsync("/api/requests", form);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await JsonOf(created)).GetProperty("id").GetInt32();
        var details = await JsonOf(await riley.GetAsync($"/api/requests/{id}"));
        Assert.False(details.GetProperty("sinkRequired").GetBoolean());
        Assert.False(details.GetProperty("clinicalCouchRequired").GetBoolean());
    }

    [Fact]
    public async Task CreatingARequest_AtATimeThatNeverHappens_Returns400NotAServerError()
    {
        var riley = await RileyAsync();
        var form = JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(ValidForm()))!;
        var skipped = TestDb.NextClocksForwardDay().AddHours(1).AddMinutes(30); // 01:30 UK on the day the clocks go forward
        form["start"] = skipped.ToString("yyyy-MM-ddTHH:mm");
        form["end"] = skipped.AddHours(2).ToString("yyyy-MM-ddTHH:mm");

        var response = await riley.PostAsJsonAsync("/api/requests", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await JsonOf(response)).GetProperty("errors");
        Assert.Contains("does not exist", errors.GetProperty("Start")[0].GetString());
    }

    [Fact]
    public async Task CreatingARequest_WithImpossibleTimesOrBuilding_Returns400()
    {
        var riley = await RileyAsync();

        var response = await riley.PostAsJsonAsync("/api/requests", new
        {
            costCode = "CC-1",
            budgetHolderName = "Dana Reed",
            budgetHolderEmail = "dana.reed@example.nhs.uk",
            buildingId = 99999,
            start = "2020-01-01T10:00",
            end = "2019-01-01T10:00",
            sinkRequired = false,
            clinicalCouchRequired = false,
            termsAccepted = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await JsonOf(response)).GetProperty("errors");
        foreach (var field in new[] { "Start", "End", "BuildingId" })
            Assert.True(errors.TryGetProperty(field, out _), $"expected an error for {field}");
    }

    // ("Submitted" is a real status but not a decision. An unknown word is rejected by ASP.NET's own
    // JSON reading, not by our code, so no test of ours could fail it and it is not tested here.)
    [Theory]
    [InlineData("Submitted")]
    [InlineData(99)] // a number that is not a status at all: must not reach the database constraint
    public async Task Deciding_WithAnythingButAcceptedOrRejected_Returns400(object decision)
    {
        var id = await CreateRequestAsync(await RileyAsync());

        var response = await (await PatAsync()).PostAsJsonAsync($"/api/requests/{id}/decision", new { decision });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Deciding_WithATooLongReason_Returns400()
    {
        var id = await CreateRequestAsync(await RileyAsync());

        var response = await (await PatAsync()).PostAsJsonAsync($"/api/requests/{id}/decision",
            new { decision = "Accepted", reason = new string('x', 501) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---- the whole journey ----

    [Fact]
    public async Task WholeJourney_CreateThenAcceptThenEmailAndAudit()
    {
        var riley = await RileyAsync();
        var pat = await PatAsync();
        var emailsBefore = factory.Email.Sent.Count;

        // Riley creates a request: it is Submitted and gets a reference.
        var created = await riley.PostAsJsonAsync("/api/requests", ValidForm());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await JsonOf(created);
        var id = body.GetProperty("id").GetInt32();
        Assert.Equal($"MPFT-CS-{id}", body.GetProperty("reference").GetString());
        Assert.Equal("Submitted", (await JsonOf(await riley.GetAsync($"/api/requests/{id}"))).GetProperty("status").GetString());

        // Pat accepts it with a reason. A second decision is refused.
        var accept = await pat.PostAsJsonAsync($"/api/requests/{id}/decision", new { decision = "Accepted", reason = "Room is free" });
        var again = await pat.PostAsJsonAsync($"/api/requests/{id}/decision", new { decision = "Rejected" });
        Assert.Equal(HttpStatusCode.NoContent, accept.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        // Riley now sees Accepted with the reason, but no audit history.
        var details = await JsonOf(await riley.GetAsync($"/api/requests/{id}"));
        Assert.Equal("Accepted", details.GetProperty("status").GetString());
        Assert.Equal("Room is free", details.GetProperty("decisionReason").GetString());
        Assert.Equal(0, details.GetProperty("history").GetArrayLength());

        // One email, to Riley.
        var email = Assert.Single(factory.Email.Sent.Skip(emailsBefore));
        Assert.Equal(TestDb.RileyEmail, email.To);
        Assert.Contains($"MPFT-CS-{id}", email.Subject);

        // Pat can see the full story on the audit trail.
        var audit = await JsonOf(await pat.GetAsync($"/api/audit?requestId={id}"));
        var actions = audit.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("action").GetString()).ToList();
        Assert.Equal(actions.Count, audit.GetProperty("total").GetInt32());
        Assert.Contains("RequestCreated", actions);
        Assert.Contains("RequestAccepted", actions);
        Assert.Contains("EmailSent", actions);
        Assert.DoesNotContain("RequestRejected", actions);
    }

    [Fact]
    public async Task Locations_ListsRegionsSitesAndBuildings()
    {
        var regions = await JsonOf(await (await RileyAsync()).GetAsync("/api/locations"));

        var region = regions.EnumerateArray().First(r => r.GetProperty("name").GetString() == "Staffordshire");
        var site = region.GetProperty("sites")[0];
        Assert.Equal("Stafford Hub", site.GetProperty("name").GetString());
        Assert.Equal("Alder House", site.GetProperty("buildings")[0].GetProperty("name").GetString());
    }
}
