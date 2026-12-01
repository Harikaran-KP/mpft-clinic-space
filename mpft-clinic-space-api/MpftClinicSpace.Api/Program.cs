using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Api.Data;
using MpftClinicSpace.Api.Entities;
using MpftClinicSpace.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Send enums as text ("Submitted") rather than numbers.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<IEmailSender, EmailSender>();
builder.Services.AddScoped<DecisionEmailService>();
builder.Services.AddScoped<RequestService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        // An API should answer 401 / 403, not redirect to a login page.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        // Runs when a signed-in user lacks the required role. Every such denial is audited.
        options.Events.OnRedirectToAccessDenied = async context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;

            var services = context.HttpContext.RequestServices;
            var user = context.HttpContext.User;
            services.GetRequiredService<AuditService>().Record(
                AuditAction.AccessDenied,
                int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
                user.FindFirstValue(ClaimTypes.Email)!,
                details: $"{context.Request.Method} {context.Request.Path}");
            await services.GetRequiredService<AppDbContext>().SaveChangesAsync();
        };
    });
builder.Services.AddAuthorization();

// Slows down password guessing: each IP address may try to sign in a limited number of times a minute.
// (Behind a proxy every user would share one address; the proxy's forwarded address would be needed.)
var loginPerMinute = builder.Configuration.GetValue("RateLimit:LoginPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = loginPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Local development only: create or update the database and load the starting data,
// so a reviewer only needs to run the app.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
}

app.UseHttpsRedirection();

// Protection against cross-site request forgery, on top of the SameSite=Strict cookie: any call that
// changes data must carry a custom header. A page on another site cannot add one to a form post, and a
// browser will not send one cross-origin unless the API allows it (it does not). The web app sends it.
const string csrfHeader = "X-Requested-With";
const string csrfValue = "XMLHttpRequest";
app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    var changesData = !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method));

    if (changesData && context.Request.Path.StartsWithSegments("/api") && context.Request.Headers[csrfHeader] != csrfValue)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new { message = $"Requests that change data must send the header {csrfHeader}: {csrfValue}." });
        return;
    }

    await next();
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Lets the automated tests start the whole app (WebApplicationFactory<Program>).
public partial class Program;
