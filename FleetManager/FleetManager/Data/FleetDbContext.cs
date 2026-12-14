using FleetManager.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Data;

public class FleetDbContext(DbContextOptions<FleetDbContext> options) : DbContext(options)
{
    public DbSet<Fleet> Fleets => Set<Fleet>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Vehicle>().HasIndex(v => v.PlateNumber).IsUnique();
        b.Entity<Vehicle>()
            .HasOne(v => v.Fleet).WithMany(f => f.Vehicles)
            .HasForeignKey(v => v.FleetId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Driver>().HasIndex(d => d.LicenseNumber).IsUnique();
        b.Entity<Driver>()
            .HasOne(d => d.Fleet).WithMany(f => f.Drivers)
            .HasForeignKey(d => d.FleetId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Driver>()
            .HasOne(d => d.Vehicle).WithMany()
            .HasForeignKey(d => d.VehicleId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<MaintenanceRecord>()
            .HasOne(m => m.Vehicle).WithMany(v => v.MaintenanceRecords)
            .HasForeignKey(m => m.VehicleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<MaintenanceRecord>().Property(m => m.Cost).HasPrecision(18, 2);
    }
}