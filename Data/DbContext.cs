using Microsoft.EntityFrameworkCore;
using TruckVisitApi.Models;

namespace TruckVisitApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<TruckVisit> Visits => Set<TruckVisit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TruckVisit>(e =>
        {
            e.HasKey(v => v.Id);
            e.Property(v => v.TruckLicensePlate).IsRequired().HasMaxLength(20);
            e.Property(v => v.Status).HasConversion<string>();
            e.Property(v => v.CreatedBy).IsRequired().HasMaxLength(100);
            e.Property(v => v.UpdatedBy).IsRequired().HasMaxLength(100);

            // Driver stored as owned type on the Visits table
            e.OwnsOne(v => v.Driver, d =>
            {
                d.Property(x => x.FirstName).HasColumnName("DriverFirstName").HasMaxLength(50);
                d.Property(x => x.LastName).HasColumnName("DriverLastName").HasMaxLength(50);
            });

            // Activities stored in a separate table
            e.OwnsMany(v => v.Activities, a =>
            {
                a.ToTable("Activities");
                a.WithOwner().HasForeignKey("VisitId");
                a.Property<int>("Id");
                a.HasKey("Id");
                a.Property(x => x.Type).HasConversion<string>();
                a.Property(x => x.UnitNumber).IsRequired().HasMaxLength(50);
            });
        });
    }
}