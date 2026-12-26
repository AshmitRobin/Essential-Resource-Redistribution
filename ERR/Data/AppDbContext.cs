using ERR.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ERR.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<Distribution> Distributions => Set<Distribution>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<OtpCode>(e =>
        {
            e.Property(o => o.Purpose).HasMaxLength(20);
            e.Property(o => o.CodeHash).HasMaxLength(64);
            e.HasIndex(o => new { o.UserId, o.Purpose });
            e.HasOne<AppUser>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Category>(e =>
        {
            e.Property(c => c.CategoryName).HasMaxLength(60);
            e.HasIndex(c => c.CategoryName).IsUnique();
            e.HasData(
                new Category { CategoryId = 1, CategoryName = "Clothes" },
                new Category { CategoryId = 2, CategoryName = "Books" },
                new Category { CategoryId = 3, CategoryName = "Furniture" },
                new Category { CategoryId = 4, CategoryName = "Bedding" },
                new Category { CategoryId = 5, CategoryName = "Stationery" },
                new Category { CategoryId = 6, CategoryName = "Electronics" });
        });

        b.Entity<Resource>(e =>
        {
            e.Property(r => r.Name).HasMaxLength(120);
            e.Property(r => r.Description).HasMaxLength(1000);
            e.Property(r => r.Status).HasMaxLength(20);
            e.Property(r => r.RemovedReason).HasMaxLength(300);
            e.HasOne(r => r.Donor).WithMany().HasForeignKey(r => r.DonorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Category).WithMany(c => c.Resources).HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Request>(e =>
        {
            e.Property(r => r.Status).HasMaxLength(20);
            e.HasOne(r => r.Beneficiary).WithMany().HasForeignKey(r => r.BeneficiaryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Resource).WithMany(x => x.Requests).HasForeignKey(r => r.ResourceId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Distribution>(e =>
        {
            e.Property(d => d.Status).HasMaxLength(20);
            e.Property(d => d.Remarks).HasMaxLength(500);
            e.HasOne(d => d.Request).WithOne(r => r.Distribution).HasForeignKey<Distribution>(d => d.RequestId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
