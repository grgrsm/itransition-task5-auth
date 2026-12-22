using Microsoft.AspNetCore.Mvc;
using UserManagement.Models;
using UserManagement.Services;
namespace UserManagement.Controllers;

public class UsersController(UserManagementService users) : Controller
{
    public async Task<IActionResult> Index(string sort = "login", bool desc = true) =>
        View(new UserListViewModel(await users.ListAsync(sort, desc), sort, desc));

    [HttpPost] public Task<IActionResult> Block(int[] ids) => Done(users.BlockAsync(ids), "blocked");
    [HttpPost] public Task<IActionResult> Unblock(int[] ids) => Done(users.UnblockAsync(ids), "unblocked");
    [HttpPost] public Task<IActionResult> Delete(int[] ids) => Done(users.DeleteAsync(ids), "deleted");
    [HttpPost] public Task<IActionResult> DeleteUnverified() => Done(users.DeleteUnverifiedAsync(), "unverified deleted");

    // NOTE: after self-block or self-delete the redirected request fails validation and lands on login.
    private async Task<IActionResult> Done(Task<int> operation, string verb)
    {
        TempData["Kind"] = "success";
        TempData["Message"] = $"Users {verb}: {await operation}.";
        return RedirectToAction(nameof(Index));
    }
}
