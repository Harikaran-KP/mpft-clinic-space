using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MpftClinicSpace.Api.Data;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Tests.Support;

// Starts the real app in memory, with an in-memory SQLite database and a fake email sender.
// Sample users (as in the exercise): Riley and Alex are requesters, Pat is an admin.
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public FakeEmailSender Email { get; } = new();

    public const string RequesterPassword = "Password123!";
    public const string AdminPassword = "AdminPass!23";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so the app does not try to migrate and seed SQL Server.
        builder.UseEnvironment("Testing");
        // The tests sign in many times from one address; the limit has its own test.
        builder.UseSetting("RateLimit:LoginPerMinute", "1000");

        builder.ConfigureServices(services =>
        {
            // Remove everything the app registered for its SQL Server AppDbContext
            // (the context itself, its options, and its options configuration).
            var sqlServerRegistrations = services
                .Where(d => d.ServiceType == typeof(AppDbContext) || d.ServiceType.GenericTypeArguments.Contains(typeof(AppDbContext)))
                .ToList();
            foreach (var registration in sqlServerRegistrations)
                services.Remove(registration);

            connection.Open();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Email);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        db.Regions.Add(new Region
        {
            Name = "Staffordshire",
            Sites = [new Site { Name = "Stafford Hub", Buildings = [new Building { Name = "Alder House" }] }]
        });
        db.Users.AddRange(
            NewUser("Riley Green", TestDb.RileyEmail, Role.Requester, RequesterPassword),
            NewUser("Alex Evans", TestDb.AlexEmail, Role.Requester, RequesterPassword),
            NewUser("Pat Jones", TestDb.PatEmail, Role.Admin, AdminPassword));
        db.SaveChanges();

        return host;
    }

    // A low BCrypt work factor keeps the tests fast; the app itself uses 12.
    private static User NewUser(string name, string email, Role role, string password) => new()
    {
        FullName = name,
        Email = email,
        Role = role,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 4)
    };

    public int CountAudit(AuditAction action)
    {
        using var scope = Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AppDbContext>().AuditLogs.Count(a => a.Action == action);
    }

    public int BuildingId()
    {
        using var scope = Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AppDbContext>().Buildings.Select(b => b.Id).First();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        connection.Dispose();
    }
}
