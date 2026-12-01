using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Tests.Support;

public record SentEmail(string To, string Subject, string Body);

// Records emails instead of sending them, and can be told to fail.
public class FakeEmailSender : IEmailSender
{
    public List<SentEmail> Sent { get; } = [];
    public Exception? FailWith { get; set; }

    public Task SendAsync(string to, string subject, string htmlBody)
    {
        if (FailWith is not null) throw FailWith;
        Sent.Add(new SentEmail(to, subject, htmlBody));
        return Task.CompletedTask;
    }
}
