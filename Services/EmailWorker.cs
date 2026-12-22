using Microsoft.EntityFrameworkCore;
using Resend;
using UserManagement.Data;
using UserManagement.Models;
namespace UserManagement.Services;

public class EmailWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<EmailWorker> log) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(2);
    private const int MaxAttempts = 5;

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try { await ProcessNextAsync(stop); }
            catch (Exception e) when (!stop.IsCancellationRequested) { log.LogError(e, "Email queue failed"); }
            await Task.Delay(PollInterval, stop);
        }
    }

    // NOTE: a job is removed only after the provider accepts the email.
    private async Task ProcessNextAsync(CancellationToken stop)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var job = await db.EmailJobs.Where(j => j.NextAttemptAt <= DateTime.UtcNow && j.Attempts < MaxAttempts)
            .OrderBy(j => j.NextAttemptAt).FirstOrDefaultAsync(stop);
        if (job is null) return;
        try
        {
            await SendAsync(db, scope.ServiceProvider.GetRequiredService<IResend>(), job.UserId, stop);
            db.EmailJobs.Remove(job);
        }
        catch (Exception e) when (!stop.IsCancellationRequested)
        {
            log.LogError(e, "Delivery failed for job {JobId}", job.Id);
            job.Attempts++;
            job.NextAttemptAt = DateTime.UtcNow + RetryDelay;
        }
        await db.SaveChangesAsync(stop);
    }

    private async Task SendAsync(AppDbContext db, IResend resend, int userId, CancellationToken stop)
    {
        var user = await db.Users.SingleAsync(u => u.Id == userId, stop);
        var token = await IssueTokenAsync(db, userId, stop);
        var link = $"{config["APP_BASE_URL"]!.TrimEnd('/')}/Account/Confirm?token={token}";
        var message = new EmailMessage { From = config["EMAIL_FROM"]!, Subject = "Confirm your email",
            HtmlBody = $"<p>Confirm your account:</p><p><a href=\"{link}\">Confirm email</a></p>" };
        message.To.Add(user.NormalizedEmail);
        await resend.EmailSendAsync(message, stop);
    }

    private async Task<string> IssueTokenAsync(AppDbContext db, int userId, CancellationToken stop)
    {
        var token = Tokens.GetUniqIdValue();
        var now = DateTime.UtcNow;
        // IMPORTANT: only the hash is stored.
        db.Tokens.Add(new EmailConfirmationToken { UserId = userId, TokenHash = Tokens.Hash(token),
            CreatedAt = now, ExpiresAt = now.AddHours(config.GetValue("Email:TokenHours", 24)) });
        await db.SaveChangesAsync(stop);
        return token;
    }
}
