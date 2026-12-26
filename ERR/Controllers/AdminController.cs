using ERR.Data;
using ERR.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace ERR.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController(AppDbContext db, UserManager<AppUser> users) : Controller
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ViewBag.Name = (await users.GetUserAsync(User))?.FullName;
        await next();
    }

    IQueryable<UserRow> UserRows() =>
        from u in db.Users
        join ur in db.UserRoles on u.Id equals ur.UserId
        join r in db.Roles on ur.RoleId equals r.Id
        select new UserRow
        {
            Id = u.Id, FullName = u.FullName, Email = u.Email ?? "", Phone = u.PhoneNumber,
            OrgName = u.OrgName, Status = u.Status, CreatedAt = u.CreatedAt, Role = r.Name ?? ""
        };

    // ---------- Dashboard ----------
    public async Task<IActionResult> Index()
    {
        var roleCounts = await (from ur in db.UserRoles
                                join r in db.Roles on ur.RoleId equals r.Id
                                group r by r.Name into g
                                select new { Role = g.Key, N = g.Count() })
                               .ToDictionaryAsync(x => x.Role ?? "", x => x.N);

        var vm = new DashboardViewModel
        {
            Donors = roleCounts.GetValueOrDefault(AppRoles.Donor),
            Beneficiaries = roleCounts.GetValueOrDefault(AppRoles.Beneficiary),
            ActiveListings = await db.Resources.CountAsync(r => r.Status == Statuses.Available),
            PendingRequests = await db.Requests.CountAsync(r => r.Status == Statuses.Pending),
            Distributions = await db.Distributions.CountAsync(),
            Categories = await db.Categories.CountAsync(c => c.IsActive),
            NewUsers = await UserRows().OrderByDescending(u => u.CreatedAt).Take(5).ToListAsync(),
            LatestRequests = await db.Requests.Include(r => r.Resource).Include(r => r.Beneficiary)
                .OrderByDescending(r => r.RequestDate).Take(5).ToListAsync()
        };
        return View(vm);
    }

    // ---------- Users ----------
    public async Task<IActionResult> Users(string? q, string? role, string? status, int page = 1)
    {
        var rows = UserRows();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            rows = rows.Where(u => u.FullName.Contains(q) || u.Email.Contains(q) || (u.OrgName != null && u.OrgName.Contains(q)));
        }
        if (!string.IsNullOrEmpty(role)) rows = rows.Where(u => u.Role == role);
        if (!string.IsNullOrEmpty(status)) rows = rows.Where(u => u.Status == status);

        ViewBag.Q = q; ViewBag.Role = role; ViewBag.Status = status;
        return View(await PagedList<UserRow>.CreateAsync(rows.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.FullName), page));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetUserStatus(string id, string status)
    {
        if (status != Statuses.Active && status != Statuses.Suspended) return BadRequest();
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (await users.IsInRoleAsync(user, AppRoles.Admin))
        {
            TempData["Error"] = "Admin accounts cannot be changed here.";
            return RedirectToAction(nameof(Users));
        }

        user.Status = status;
        await users.UpdateAsync(user);
        if (status == Statuses.Suspended) await users.UpdateSecurityStampAsync(user);

        TempData["Ok"] = $"{user.FullName} is now {status.ToLower()}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (await users.IsInRoleAsync(user, AppRoles.Admin))
        {
            TempData["Error"] = "Admin accounts cannot be deleted here.";
            return RedirectToAction(nameof(Users));
        }
        if (await db.Resources.AnyAsync(r => r.DonorId == id) || await db.Requests.AnyAsync(r => r.BeneficiaryId == id))
        {
            TempData["Error"] = "This user has listings or requests on record. Suspend the account instead.";
            return RedirectToAction(nameof(Users));
        }

        await users.DeleteAsync(user);
        TempData["Ok"] = $"{user.FullName} was deleted.";
        return RedirectToAction(nameof(Users));
    }

    // ---------- Listings ----------
    public async Task<IActionResult> Listings(string? q, int? categoryId, string? status, int page = 1)
    {
        var rows = db.Resources.Include(r => r.Donor).Include(r => r.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            rows = rows.Where(r => r.Name.Contains(q) || r.Donor!.FullName.Contains(q));
        }
        if (categoryId is not null) rows = rows.Where(r => r.CategoryId == categoryId);
        if (!string.IsNullOrEmpty(status)) rows = rows.Where(r => r.Status == status);

        ViewBag.Q = q; ViewBag.CategoryId = categoryId; ViewBag.Status = status;
        ViewBag.Categories = await db.Categories.OrderBy(c => c.CategoryName).ToListAsync();
        return View(await PagedList<Resource>.CreateAsync(rows.OrderByDescending(r => r.DateListed), page));
    }

    [HttpGet]
    public async Task<IActionResult> RemoveListing(int id)
    {
        var item = await db.Resources.Include(r => r.Donor).Include(r => r.Category).FirstOrDefaultAsync(r => r.ResourceId == id);
        if (item is null) return NotFound();
        if (item.Status == Statuses.Removed) return RedirectToAction(nameof(Listings));
        return View(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveListing(int id, string? reason)
    {
        var item = await db.Resources.Include(r => r.Donor).Include(r => r.Category).FirstOrDefaultAsync(r => r.ResourceId == id);
        if (item is null) return NotFound();

        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > 300)
        {
            ViewBag.Error = "Give a reason for removing it (up to 300 characters).";
            ViewBag.Reason = reason;
            return View(item);
        }

        item.Status = Statuses.Removed;
        item.RemovedReason = reason;
        item.RemovedAt = DateTime.UtcNow;

        var pending = await db.Requests.Where(r => r.ResourceId == id && r.Status == Statuses.Pending).ToListAsync();
        foreach (var r in pending) r.Status = Statuses.Rejected;
        await db.SaveChangesAsync();

        TempData["Ok"] = $"\"{item.Name}\" was removed" + (pending.Count > 0 ? $" and {pending.Count} pending request(s) were rejected." : ".");
        return RedirectToAction(nameof(Listings));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreListing(int id)
    {
        var item = await db.Resources.FindAsync(id);
        if (item is null) return NotFound();

        item.Status = item.Quantity > 0 ? Statuses.Available : Statuses.Completed;
        item.RemovedReason = null;
        item.RemovedAt = null;
        await db.SaveChangesAsync();

        TempData["Ok"] = $"\"{item.Name}\" was restored.";
        return RedirectToAction(nameof(Listings));
    }

    // ---------- Categories ----------
    public async Task<IActionResult> Categories()
    {
        var rows = await db.Categories.OrderBy(c => c.CategoryName)
            .Select(c => new CategoryRow { Id = c.CategoryId, Name = c.CategoryName, IsActive = c.IsActive, Listings = c.Resources.Count })
            .ToListAsync();
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string? name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 60)
            TempData["Error"] = "Enter a category name (up to 60 characters).";
        else if (await db.Categories.AnyAsync(c => c.CategoryName == name))
            TempData["Error"] = "That category already exists.";
        else
        {
            db.Categories.Add(new Category { CategoryName = name });
            await db.SaveChangesAsync();
            TempData["Ok"] = $"\"{name}\" was added.";
        }
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var cat = await db.Categories.FindAsync(id);
        if (cat is null) return NotFound();
        return View(cat);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(int id, string? name)
    {
        var cat = await db.Categories.FindAsync(id);
        if (cat is null) return NotFound();

        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 60)
            ViewBag.Error = "Enter a category name (up to 60 characters).";
        else if (await db.Categories.AnyAsync(c => c.CategoryName == name && c.CategoryId != id))
            ViewBag.Error = "That category already exists.";
        else
        {
            cat.CategoryName = name;
            await db.SaveChangesAsync();
            TempData["Ok"] = "Category renamed.";
            return RedirectToAction(nameof(Categories));
        }
        ViewBag.Name = name;
        return View(cat);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCategory(int id)
    {
        var cat = await db.Categories.FindAsync(id);
        if (cat is null) return NotFound();

        cat.IsActive = !cat.IsActive;
        await db.SaveChangesAsync();
        TempData["Ok"] = $"\"{cat.CategoryName}\" is now {(cat.IsActive ? "active" : "hidden")}.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var cat = await db.Categories.FindAsync(id);
        if (cat is null) return NotFound();

        if (await db.Resources.AnyAsync(r => r.CategoryId == id))
            TempData["Error"] = "This category has listings. Hide it instead of deleting.";
        else
        {
            db.Categories.Remove(cat);
            await db.SaveChangesAsync();
            TempData["Ok"] = $"\"{cat.CategoryName}\" was deleted.";
        }
        return RedirectToAction(nameof(Categories));
    }

    // ---------- Records ----------
    public async Task<IActionResult> Requests(string? q, string? status, int page = 1)
    {
        var rows = db.Requests.Include(r => r.Resource).ThenInclude(x => x!.Donor).Include(r => r.Beneficiary).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            rows = rows.Where(r => r.Resource!.Name.Contains(q) || r.Beneficiary!.FullName.Contains(q)
                                   || (r.Beneficiary!.OrgName != null && r.Beneficiary!.OrgName.Contains(q)));
        }
        if (!string.IsNullOrEmpty(status)) rows = rows.Where(r => r.Status == status);

        ViewBag.Q = q; ViewBag.Status = status;
        return View(await PagedList<ERR.Models.Request>.CreateAsync(rows.OrderByDescending(r => r.RequestDate), page));
    }

    public async Task<IActionResult> Distributions(string? q, int page = 1)
    {
        var rows = db.Distributions
            .Include(d => d.Request).ThenInclude(r => r!.Resource).ThenInclude(x => x!.Donor)
            .Include(d => d.Request).ThenInclude(r => r!.Beneficiary)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            rows = rows.Where(d => d.Request!.Resource!.Name.Contains(q)
                                   || d.Request!.Resource!.Donor!.FullName.Contains(q)
                                   || d.Request!.Beneficiary!.FullName.Contains(q));
        }

        ViewBag.Q = q;
        return View(await PagedList<Distribution>.CreateAsync(rows.OrderByDescending(d => d.DistributionDate), page));
    }
}
