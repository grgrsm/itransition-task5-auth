namespace UserManagement.Models;

public enum UserStatus { Unverified, Active, Blocked }

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string NormalizedEmail { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
}

public class EmailConfirmationToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

// NOTE: persisted queue, so pending emails survive an application restart.
public class EmailJob
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int Attempts { get; set; }
    public DateTime NextAttemptAt { get; set; }
}
