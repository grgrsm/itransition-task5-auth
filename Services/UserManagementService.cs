using Microsoft.EntityFrameworkCore;
using UserManagement.Data;
using UserManagement.Models;
namespace UserManagement.Services;

public class UserManagementService(AppDbContext db)
{
    public async Task<List<UserRow>> ListAsync(string sort, bool desc)
    {
        IQueryable<User> query = sort switch
        {
            "name" => desc ? db.Users.OrderByDescending(u => u.Name) : db.Users.OrderBy(u => u.Name),
            "email" => desc ? db.Users.OrderByDescending(u => u.NormalizedEmail) : db.Users.OrderBy(u => u.NormalizedEmail),
            "status" => desc ? db.Users.OrderByDescending(u => u.Status) : db.Users.OrderBy(u => u.Status),
            _ => desc ? db.Users.OrderBy(u => u.LastLoginAt == null).ThenByDescending(u => u.LastLoginAt) : db.Users.OrderBy(u => u.LastLoginAt)
        };
        return await query.Select(u => new UserRow(u.Id, u.Name, u.NormalizedEmail, u.LastLoginAt, u.Status)).ToListAsync();
    }

    private IQueryable<User> Selected(int[] ids) => db.Users.Where(u => ids.Contains(u.Id));

    public Task<int> BlockAsync(int[] ids) => Selected(ids).Where(u => u.Status != UserStatus.Blocked)
        .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Blocked));

    public Task<int> UnblockAsync(int[] ids) => Selected(ids).Where(u => u.Status == UserStatus.Blocked)
        .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Active));

    // IMPORTANT: physical deletion; tokens and email jobs cascade.
    public Task<int> DeleteAsync(int[] ids) => Selected(ids).ExecuteDeleteAsync();

    public Task<int> DeleteUnverifiedAsync() => db.Users.Where(u => u.Status == UserStatus.Unverified).ExecuteDeleteAsync();
}
