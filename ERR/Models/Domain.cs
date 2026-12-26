namespace ERR.Models;

public static class Statuses
{
    public const string Active = "Active", Suspended = "Suspended";
    public const string Available = "Available", Removed = "Removed";
    public const string Pending = "Pending", Accepted = "Accepted", Rejected = "Rejected", Completed = "Completed";
}

public class Category
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<Resource> Resources { get; set; } = new();
}

public class Resource
{
    public int ResourceId { get; set; }
    public string DonorId { get; set; } = "";
    public AppUser? Donor { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = Statuses.Available;
    public DateTime DateListed { get; set; } = DateTime.UtcNow;
    public string? RemovedReason { get; set; }
    public DateTime? RemovedAt { get; set; }
    public List<Request> Requests { get; set; } = new();
}

public class Request
{
    public int RequestId { get; set; }
    public int ResourceId { get; set; }
    public Resource? Resource { get; set; }
    public string BeneficiaryId { get; set; } = "";
    public AppUser? Beneficiary { get; set; }
    public int QuantityRequested { get; set; }
    public string Status { get; set; } = Statuses.Pending;
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;
    public Distribution? Distribution { get; set; }
}

public class Distribution
{
    public int DistributionId { get; set; }
    public int RequestId { get; set; }
    public Request? Request { get; set; }
    public DateTime DistributionDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = Statuses.Completed;
    public string? Remarks { get; set; }
}
