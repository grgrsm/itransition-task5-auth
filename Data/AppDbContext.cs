using Microsoft.EntityFrameworkCore;
using UserManagement.Models;
namespace UserManagement.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string EmailIndex = "UX_Users_NormalizedEmail";
    public DbSet<User> Users => Set<User>();
    public DbSet<EmailConfirmationToken> Tokens => Set<EmailConfirmationToken>();
    public DbSet<EmailJob> EmailJobs => Set<EmailJob>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // IMPORTANT: the unique index is the final authority for email uniqueness.
        b.Entity<User>().HasIndex(u => u.NormalizedEmail).IsUnique().HasDatabaseName(EmailIndex);
        b.Entity<EmailConfirmationToken>().HasIndex(t => t.TokenHash).IsUnique();
        b.Entity<EmailConfirmationToken>().HasOne<User>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<EmailJob>().HasOne<User>().WithMany().HasForeignKey(j => j.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
