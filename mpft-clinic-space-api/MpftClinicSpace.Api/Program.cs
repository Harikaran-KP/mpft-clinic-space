using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Lets the automated tests start the whole app (WebApplicationFactory<Program>).
public partial class Program;
