using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;

namespace FleetManager.Services;

public interface IFleetService
{
    Task<List<Fleet>> GetAllAsync();
    Task<Fleet> GetByIdAsync(int id);
    Task CreateAsync(Fleet fleet);
    Task UpdateAsync(Fleet fleet);
    Task DeleteAsync(int id);
    Task<FleetStatistics> GetStatisticsAsync(int id);
}

public class FleetService(
    IRepository<Fleet> fleets,
    IVehicleRepository vehicles,
    IDriverRepository drivers) : IFleetService
{
    public Task<List<Fleet>> GetAllAsync() => fleets.GetAllAsync();

    public async Task<Fleet> GetByIdAsync(int id) =>
        await fleets.GetByIdAsync(id) ?? throw new NotFoundException($"Автопарк з Id {id} не знайдено.");

    public async Task CreateAsync(Fleet fleet)
    {
        ValidateCapacity(fleet.MaxVehicles);
        await fleets.AddAsync(fleet);
    }

    public async Task UpdateAsync(Fleet fleet)
    {
        var existing = await GetByIdAsync(fleet.Id);
        ValidateCapacity(fleet.MaxVehicles);

        var count = await vehicles.CountByFleetAsync(fleet.Id);
        if (fleet.MaxVehicles < count)
            throw new BusinessRuleException(
                $"Не можна зменшити місткість до {fleet.MaxVehicles}: в автопарку вже {count} авто.");

        existing.Name = fleet.Name;
        existing.City = fleet.City;
        existing.MaxVehicles = fleet.MaxVehicles;
        await fleets.UpdateAsync(existing);
    }

    public async Task DeleteAsync(int id)
    {
        var fleet = await GetByIdAsync(id);
        if (await vehicles.CountByFleetAsync(id) > 0 || (await drivers.GetByFleetAsync(id)).Count > 0)
            throw new BusinessRuleException("Не можна видалити автопарк, у якому є авто або водії.");

        await fleets.DeleteAsync(fleet);
    }

    public async Task<FleetStatistics> GetStatisticsAsync(int id)
    {
        var fleet = await GetByIdAsync(id);
        var fleetVehicles = await vehicles.GetByFleetAsync(id);
        var fleetDrivers = await drivers.GetByFleetAsync(id);

        return new FleetStatistics(
            fleetVehicles.Count,
            fleetVehicles.Count(v => v.Status == VehicleStatus.Active),
            fleetVehicles.Count(v => v.Status == VehicleStatus.InMaintenance),
            fleetVehicles.Count(v => v.NeedsService),
            fleetVehicles.Count == 0 ? 0 : Math.Round(fleetVehicles.Average(v => v.Mileage), 1),
            fleet.MaxVehicles - fleetVehicles.Count,
            fleetDrivers.Count(d => d.VehicleId == null));
    }

    private static void ValidateCapacity(int capacity)
    {
        if (capacity < Rules.MinFleetCapacity || capacity > Rules.MaxFleetCapacity)
            throw new BusinessRuleException(
                $"Місткість автопарку має бути від {Rules.MinFleetCapacity} до {Rules.MaxFleetCapacity}.");
    }
}