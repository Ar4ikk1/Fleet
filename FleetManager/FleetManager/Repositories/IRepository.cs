using FleetManager.Models;

namespace FleetManager.Repositories;

public interface IRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
}

public interface IVehicleRepository : IRepository<Vehicle>
{
    Task<List<Vehicle>> GetByFleetAsync(int fleetId);
    Task<int> CountByFleetAsync(int fleetId);
    Task<bool> PlateExistsAsync(string plate, int? excludeId = null);
}

public interface IDriverRepository : IRepository<Driver>
{
    Task<List<Driver>> GetByFleetAsync(int fleetId);
    Task<Driver?> GetByVehicleAsync(int vehicleId);
    Task<bool> LicenseExistsAsync(string licenseNumber, int? excludeId = null);
}

public interface IMaintenanceRepository : IRepository<MaintenanceRecord>
{
    Task<List<MaintenanceRecord>> GetByVehicleAsync(int vehicleId);
    Task<bool> HasOpenAsync(int vehicleId);
}