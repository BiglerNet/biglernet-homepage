using System.Threading.RateLimiting;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BiglerNet.Website;

public sealed class ContactOptions
{
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;

    /// <summary>Must be the relay's Gmail account or one of its aliases.</summary>
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string SubjectPrefix { get; set; } = "";
}

/// <param name="Website">Honeypot: hidden from people, so any value means a bot.</param>
public sealed record ContactRequest(string? Name, string? Email, string? Service, string? Message, string? Website);

public static class Contact
{
    private const string Path = "/api/contact";

    private static readonly Dictionary<string, string> Services = new()
    {
        ["custom-software"] = "Custom Software Development",
        ["it-consulting"] = "IT Consulting",
        ["system-integration"] = "System Integration",
        ["maintenance-support"] = "Maintenance & Support",
        ["other"] = "Other",
    };

    public static void AddContactForm(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<ContactOptions>(builder.Configuration.GetSection("Contact"));

        // Counters are per pod. The per-client limit runs first, so one noisy client
        // cannot use up the overall allowance that protects the mail relay's quota.
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                Limit(ClientAddress, permits: 5, TimeSpan.FromMinutes(10)),
                Limit(_ => "everyone", permits: 20, TimeSpan.FromHours(1)));
        });
    }

    public static void MapContactForm(this WebApplication app) => app.MapPost(Path, SendAsync);

    private static PartitionedRateLimiter<HttpContext> Limit(
        Func<HttpContext, string> key, int permits, TimeSpan window) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            context.Request.Path.StartsWithSegments(Path)
                ? RateLimitPartition.GetFixedWindowLimiter(key(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permits,
                    Window = window,
                })
                : RateLimitPartition.GetNoLimiter(""));

    // Cloudflare puts the visitor in Cf-Connecting-Ip; without it, Traefik's
    // X-Forwarded-For is the next best. A caller can forge these, which is why
    // there is also an overall limit.
    private static string ClientAddress(HttpContext context) =>
        context.Request.Headers["Cf-Connecting-Ip"].FirstOrDefault()
        ?? context.Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',')[^1].Trim()
        ?? context.Connection.RemoteIpAddress?.ToString()
        ?? "unknown";

    private static async Task<IResult> SendAsync(
        ContactRequest request,
        IOptions<ContactOptions> options,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.Website))
        {
            return Results.Ok();
        }

        var name = request.Name?.ReplaceLineEndings(" ").Trim() ?? "";
        var email = request.Email?.Trim() ?? "";
        var text = request.Message?.Trim() ?? "";

        if (name.Length is 0 or > 100
            || text.Length is 0 or > 5000
            || email.Length > 254
            || !MailboxAddress.TryParse(email, out var sender)
            || sender.Address != email
            || !email.Contains('@'))
        {
            return Results.BadRequest();
        }

        var service = Services.GetValueOrDefault(request.Service ?? "", "Not specified");
        var settings = options.Value;

        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress("BiglerNet website", settings.From));
        message.To.Add(MailboxAddress.Parse(settings.To));
        message.ReplyTo.Add(new MailboxAddress(name, email));
        message.Subject = $"{settings.SubjectPrefix}Website contact from {name}";
        message.Body = new TextPart("plain")
        {
            Text = $"Name: {name}\nEmail: {email}\nService: {service}\n\n{text}\n",
        };

        try
        {
            using var smtp = new SmtpClient { Timeout = 10_000 };
            // The relay is in-cluster and offers neither TLS nor authentication.
            await smtp.ConnectAsync(settings.SmtpHost, settings.SmtpPort, SecureSocketOptions.None, cancellationToken);
            await smtp.SendAsync(message, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            loggers.CreateLogger(typeof(Contact)).LogError(exception, "Could not send contact form message");
            return Results.StatusCode(StatusCodes.Status502BadGateway);
        }

        return Results.Ok();
    }
}
