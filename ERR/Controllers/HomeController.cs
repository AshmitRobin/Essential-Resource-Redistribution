using ERR.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ERR.Controllers;

[Authorize]
public class HomeController(UserManager<AppUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AppRoles.Admin)) return RedirectToAction("Index", "Admin");
        ViewBag.Name = (await users.GetUserAsync(User))?.FullName;
        return View();
    }

    [AllowAnonymous]
    public IActionResult Error() => View();

    [AllowAnonymous]
    public IActionResult Denied() => View();
}
