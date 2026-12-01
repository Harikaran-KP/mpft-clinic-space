using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MpftClinicSpace.Api.Data;
using MpftClinicSpace.Api.Dtos;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Tests.Support;

// A fresh in-memory SQLite database for one test, with the services under test wired to it.
// It holds one building and three users: Riley and Alex (requesters) and Pat (admin).
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public AppDbContext Db { get; }
    public FakeEmailSender Email { get; } = new();
    public AuditService Audit { get; }
    public RequestService Requests { get; }

    public int RileyId { get; private set; }
    public int AlexId { get; private set; }
    public int PatId { get; private set; }
    public int BuildingId { get; private set; }

    public const string RileyEmail = "riley.green@example.nhs.uk";
    public const string AlexEmail = "alex.evans@example.nhs.uk";
    public const string PatEmail = "pat.jones@example.nhs.uk";

    public TestDb(Dictionary<string, string?>? settings = null)
    {
        connection.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        Db.Database.EnsureCreated();
        Seed();

        var config = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();
        Audit = new AuditService(Db, new HttpContextAccessor());
        Requests = new RequestService(Db, Audit, new DecisionEmailService(Db, Audit, Email, config));
    }

    private void Seed()
    {
        var region = new Region
        {
            Name = "Staffordshire",
            Sites = [new Site { Name = "Stafford Hub", Buildings = [new Building { Name = "Alder House" }] }]
        };
        var riley = new User { FullName = "Riley Green", Email = RileyEmail, PasswordHash = "x", Role = Role.Requester };
        var alex = new User { FullName = "Alex Evans", Email = AlexEmail, PasswordHash = "x", Role = Role.Requester };
        var pat = new User { FullName = "Pat Jones", Email = PatEmail, PasswordHash = "x", Role = Role.Admin };

        Db.AddRange(region, riley, alex, pat);
        Db.SaveChanges();

        RileyId = riley.Id;
        AlexId = alex.Id;
        PatId = pat.Id;
        BuildingId = region.Sites[0].Buildings[0].Id;
    }

    // The next date, in the future, when the UK clocks go forward (the last Sunday of March).
    // On that day 01:00 to 02:00 UK time does not exist.
    public static DateTime NextClocksForwardDay()
    {
        var now = DateTime.UtcNow;
        for (var year = now.Year; ; year++)
        {
            var day = new DateTime(year, 3, 31);
            while (day.DayOfWeek != DayOfWeek.Sunday) day = day.AddDays(-1);
            if (day > now.AddDays(1)) return day;
        }
    }

    // A valid form, starting at 10:00 UK time a number of days from now.
    public CreateSpaceRequest ValidForm(int daysAhead = 10)
    {
        var day = RequestService.ToUkTime(DateTime.UtcNow.AddDays(daysAhead)).Date;
        var start = day.AddHours(10);

        return new CreateSpaceRequest
        {
            CostCode = "CC-1001",
            BudgetHolderName = "Dana Reed",
            BudgetHolderEmail = "dana.reed@example.nhs.uk",
            BuildingId = BuildingId,
            Start = start,
            End = start.AddHours(2),
            SinkRequired = true,
            ClinicalCouchRequired = false,
            TermsAccepted = true
        };
    }

    // Creates a request as the given requester and returns its Id.
    public async Task<int> CreateRequestAsync(int requesterId, string requesterEmail)
    {
        var (id, errors) = await Requests.CreateAsync(requesterId, requesterEmail, ValidForm());
        Assert.True(id is not null, "Test set-up failed: " + string.Join("; ", errors.Values));
        return id.Value;
    }

    public void Dispose()
    {
        Db.Dispose();
        connection.Dispose();
    }
}
