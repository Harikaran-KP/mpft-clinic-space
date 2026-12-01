using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using MpftClinicSpace.Api.Tests.Support;

namespace MpftClinicSpace.Api.Tests;

public class LoginRateLimitTests
{
    private sealed class LowLimitFactory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("RateLimit:LoginPerMinute", "3");
        }
    }

    private static HttpClient Client(ApiFactory factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return client;
    }

    private static Task<HttpResponseMessage> WrongPassword(HttpClient client) =>
        client.PostAsJsonAsync("/api/auth/login", new { email = TestDb.RileyEmail, password = "wrong" });

    [Fact]
    public async Task AfterTooManyAttempts_SigningInIsRefusedWith429_EvenWithTheRightPassword()
    {
        using var factory = new LowLimitFactory();
        var client = Client(factory);

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await WrongPassword(client)).StatusCode);

        var blocked = await client.PostAsJsonAsync("/api/auth/login",
            new { email = TestDb.RileyEmail, password = ApiFactory.RequesterPassword });

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }

    [Fact]
    public async Task OtherCalls_AreNotLimited()
    {
        using var factory = new LowLimitFactory();
        var client = Client(factory);

        for (var i = 0; i < 6; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
}
