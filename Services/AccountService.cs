using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using UserManagement.Data;
using UserManagement.Models;
namespace UserManagement.Services;

public class AccountService(AppDbContext db, IPasswordHasher<User> hasher)
{
    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public async Task<bool> RegisterAsync(RegisterViewModel model)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = CreateUser(model);
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        // IMPORTANT: the duplicate is detected by PostgreSQL itself, which is safe under concurrency.
        catch (DbUpdateException e) when (IsDuplicateEmail(e)) { return false; }
        db.EmailJobs.Add(new EmailJob { UserId = user.Id, NextAttemptAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    private User CreateUser(RegisterViewModel model)
    {
        var user = new User { Name = model.Name.Trim(), NormalizedEmail = Normalize(model.Email), CreatedAt = DateTime.UtcNow };
        user.PasswordHash = hasher.HashPassword(user, model.Password);
        return user;
    }

    private static bool IsDuplicateEmail(DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: AppDbContext.EmailIndex };

    public async Task<User?> LoginAsync(LoginViewModel model)
    {
        var email = Normalize(model.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == email);
        if (user is null || user.Status == UserStatus.Blocked || !PasswordMatches(user, model.Password)) return null;
        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return user;
    }

    private bool PasswordMatches(User user, string password) =>
        hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    public async Task<bool> ConfirmAsync(string token)
    {
        var hash = Tokens.Hash(token);
        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var valid = db.Tokens.Where(t => t.TokenHash == hash && t.UsedAt == null && t.ExpiresAt > now);
        var userId = await valid.Select(t => (int?)t.UserId).SingleOrDefaultAsync();
        // NOTE: the conditional update makes the token single-use, even for parallel clicks.
        if (userId is null || await valid.ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now)) == 0) return false;
        // NOTA BENE: only Unverified changes to Active; Blocked stays Blocked.
        await db.Users.Where(u => u.Id == userId && u.Status == UserStatus.Unverified)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Active));
        await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.EmailVerifiedAt, now));
        await transaction.CommitAsync();
        return true;
    }
}
