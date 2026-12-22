using System.ComponentModel.DataAnnotations;
namespace UserManagement.Models;

public class LoginViewModel
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    // IMPORTANT: any non-empty password is valid, even a single space.
    [Required(AllowEmptyStrings = true), MinLength(1), DisplayFormat(ConvertEmptyStringToNull = false)]
    public string Password { get; set; } = "";
}

public class RegisterViewModel : LoginViewModel
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string ConfirmPassword { get; set; } = "";
}

public record UserRow(int Id, string Name, string Email, DateTime? LastLoginAt, UserStatus Status);
public record UserListViewModel(IReadOnlyList<UserRow> Users, string Sort, bool Desc);
