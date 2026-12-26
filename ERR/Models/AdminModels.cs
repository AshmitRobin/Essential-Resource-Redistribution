using Microsoft.EntityFrameworkCore;

namespace ERR.Models;

public record PagerInfo(int Page, int Pages, int Total);

public class PagedList<T>
{
    public List<T> Items { get; init; } = new();
    public int Page { get; init; }
    public int Pages { get; init; }
    public int Total { get; init; }
    public PagerInfo Pager => new(Page, Pages, Total);

    public static async Task<PagedList<T>> CreateAsync(IQueryable<T> source, int page, int size = 10)
    {
        var total = await source.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
        page = Math.Clamp(page, 1, pages);
        var items = await source.Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedList<T> { Items = items, Page = page, Pages = pages, Total = total };
    }
}

public class UserRow
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? OrgName { get; set; }
    public string Status { get; set; } = "";
    public string Role { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class CategoryRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
    public int Listings { get; set; }
}

public class DashboardViewModel
{
    public int Donors { get; set; }
    public int Beneficiaries { get; set; }
    public int ActiveListings { get; set; }
    public int PendingRequests { get; set; }
    public int Distributions { get; set; }
    public int Categories { get; set; }
    public List<UserRow> NewUsers { get; set; } = new();
    public List<Request> LatestRequests { get; set; } = new();
}
