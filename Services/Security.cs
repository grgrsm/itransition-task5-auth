using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using UserManagement.Data;
using UserManagement.Models;
namespace UserManagement.Services;

public static class Tokens
{
    private const int TokenBytes = 32;
    // NOTE: cryptographically random, so the value is unique and unpredictable.
    public static string GetUniqIdValue() => Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenBytes));
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public static class AccountStatusValidator
{
    // NOTA BENE: the database, not the cookie, decides whether the account may continue.
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var id = int.Parse(context.Principal!.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (await db.Users.AnyAsync(u => u.Id == id && u.Status != UserStatus.Blocked)) return;
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync();
    }
}
