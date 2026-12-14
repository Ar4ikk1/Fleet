using FleetManager.Data;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetManager.Repositories;

public class EfRepository<T>(FleetDbContext db) : IRepository<T> where T : class
{
    protected FleetDbContext Db { get; } = db;

    public Task<List<T>> GetAllAsync() => Db.Set<T>().ToListAsync();

    public async Task<T?> GetByIdAsync(int id) => await Db.Set<T>().FindAsync(id);

    public async Task AddAsync(T entity)
    {
        Db.Set<T>().Add(entity);
        await Db.SaveChangesAsync();
    }

    public async Task UpdateAsync(T entity)
    {
        Db.Set<T>().Update(entity);
        await Db.SaveChangesAsync();
    }

    public async Task DeleteAsync(T entity)
    {
        Db.Set<T>().Remove(entity);
        await Db.SaveChangesAsync();
    }
}

public class VehicleRepository(FleetDbContext db) : EfRepository<Vehicle>(db), IVehicleRepository
{
    public Task<List<Vehicle>> GetByFleetAsync(int fleetId) =>
        Db.Vehicles.Where(v => v.FleetId == fleetId).OrderBy(v => v.Brand).ToListAsync();

    public Task<int> CountByFleetAsync(int fleetId) =>
        Db.Vehicles.CountAsync(v => v.FleetId == fleetId);

    public Task<bool> PlateExistsAsync(string plate, int? excludeId = null) =>
        Db.Vehicles.AnyAsync(v => v.PlateNumber == plate && v.Id != excludeId);
}

public class DriverRepository(FleetDbContext db) : EfRepository<Driver>(db), IDriverRepository
{
    public Task<List<Driver>> GetByFleetAsync(int fleetId) =>
        Db.Drivers.Where(d => d.FleetId == fleetId).OrderBy(d => d.FullName).ToListAsync();

    public Task<Driver?> GetByVehicleAsync(int vehicleId) =>
        Db.Drivers.FirstOrDefaultAsync(d => d.VehicleId == vehicleId);

    public Task<bool> LicenseExistsAsync(string licenseNumber, int? excludeId = null) =>
        Db.Drivers.AnyAsync(d => d.LicenseNumber == licenseNumber && d.Id != excludeId);
}

public class MaintenanceRepository(FleetDbContext db) : EfRepository<MaintenanceRecord>(db), IMaintenanceRepository
{
    public Task<List<MaintenanceRecord>> GetByVehicleAsync(int vehicleId) =>
        Db.MaintenanceRecords.Where(m => m.VehicleId == vehicleId)
            .OrderByDescending(m => m.ScheduledDate).ToListAsync();

    public Task<bool> HasOpenAsync(int vehicleId) =>
        Db.MaintenanceRecords.AnyAsync(m => m.VehicleId == vehicleId && !m.IsCompleted);
}