using System.Net;
using MpftClinicSpace.Api.Entities;

namespace MpftClinicSpace.Api.Services;

// The HTML for the decision email. Styles are inline because email apps ignore stylesheets.
// Every value is HTML-encoded, because names and reasons are typed by people.
public static class DecisionEmailTemplate
{
    public static string Build(ClinicSpaceRequest request, string? intendedRecipient)
    {
        var accepted = request.Status == RequestStatus.Accepted;
        var outcome = accepted ? "accepted" : "rejected";
        var colour = accepted ? "#007f3b" : "#d5281b";
        var reference = RequestService.Reference(request.Id);

        var testBanner = intendedRecipient is null
            ? ""
            : $"""
              <p style="margin:0 0 12px;padding:10px;background:#ffeb3b;font-size:14px;">
              <strong>Test mode:</strong> this email was meant for {Encode(intendedRecipient)}.</p>
              """;

        var rows = Row("Reference", reference)
            + Row("Location", $"{request.Building.Name}, {request.Building.Site.Name}")
            + Row("Start", FormatUk(request.StartUtc))
            + Row("End", FormatUk(request.EndUtc))
            + (request.DecisionReason is null ? "" : Row("Reason given", request.DecisionReason));

        return $"""
            <div style="max-width:600px;margin:0 auto;font-family:Arial,sans-serif;color:#212b32;">
            {testBanner}
            <div style="background:#005eb8;color:#ffffff;padding:16px 20px;font-size:20px;font-weight:bold;">MPFT Clinic Space</div>
            <div style="border:1px solid #d8dde0;border-top:0;padding:20px;">
            <p style="margin-top:0;">Hello {Encode(request.Requester.FullName)},</p>
            <p style="border-left:6px solid {colour};background:#f0f4f5;padding:12px 16px;font-size:18px;">
            Your clinical space request has been <strong style="color:{colour};">{outcome}</strong>.</p>
            <table style="width:100%;border-collapse:collapse;">{rows}</table>
            <p>You can see this request under <strong>My requests</strong> in MPFT Clinic Space.</p>
            <p style="margin-bottom:0;font-size:13px;color:#4c6272;">This is an automated message. Please do not reply.</p>
            </div>
            </div>
            """;
    }

    private static string Row(string label, string value) => $"""
        <tr>
        <th scope="row" style="text-align:left;vertical-align:top;padding:8px 12px 8px 0;border-bottom:1px solid #d8dde0;width:35%;">{label}</th>
        <td style="padding:8px 0;border-bottom:1px solid #d8dde0;">{Encode(value)}</td>
        </tr>
        """;

    private static string FormatUk(DateTime utc) =>
        $"{RequestService.ToUkTime(utc):dd MMM yyyy, HH:mm}";

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
