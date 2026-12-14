using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;

namespace FleetManager.Services;

public interface IMaintenanceService
{
    Task<List<MaintenanceRecord>> GetByVehicleAsync(int vehicleId);
    Task ScheduleAsync(MaintenanceRecord record);
    Task CompleteAsync(int recordId, decimal cost);
}

public class MaintenanceService(
    IMaintenanceRepository records,
    IVehicleRepository vehicles,
    TimeProvider time) : IMaintenanceService
{
    public Task<List<MaintenanceRecord>> GetByVehicleAsync(int vehicleId) =>
        records.GetByVehicleAsync(vehicleId);

    public async Task ScheduleAsync(MaintenanceRecord record)
    {
        var vehicle = await vehicles.GetByIdAsync(record.VehicleId)
            ?? throw new NotFoundException($"Авто з Id {record.VehicleId} не знайдено.");

        if (vehicle.Status == VehicleStatus.Decommissioned)
            throw new BusinessRuleException("Списане авто не можна відправити на ТО.");
        if (record.ScheduledDate < time.Today())
            throw new BusinessRuleException("Дата ТО не може бути в минулому.");
        if (record.Cost < 0)
            throw new BusinessRuleException("Вартість не може бути від'ємною.");
        if (await records.HasOpenAsync(vehicle.Id))
            throw new BusinessRuleException("Для цього авто вже є незавершене ТО.");

        record.IsCompleted = false;
        record.MileageAtService = null;
        await records.AddAsync(record);

        vehicle.Status = VehicleStatus.InMaintenance;
        await vehicles.UpdateAsync(vehicle);
    }

    public async Task CompleteAsync(int recordId, decimal cost)
    {
        var record = await records.GetByIdAsync(recordId)
            ?? throw new NotFoundException($"Запис ТО з Id {recordId} не знайдено.");
        if (record.IsCompleted)
            throw new BusinessRuleException("ТО вже завершено.");
        if (cost < 0)
            throw new BusinessRuleException("Вартість не може бути від'ємною.");

        var vehicle = await vehicles.GetByIdAsync(record.VehicleId)
            ?? throw new NotFoundException($"Авто з Id {record.VehicleId} не знайдено.");
         if (vehicle.Status == VehicleStatus.Decommissioned)
            throw new BusinessRuleException("Не можна завершити ТО для списаного авто.");

        record.IsCompleted = true;
        record.MileageAtService = vehicle.Mileage;
        record.Cost = cost;
        await records.UpdateAsync(record);

        vehicle.LastServiceMileage = vehicle.Mileage;
        vehicle.Status = VehicleStatus.Active;
        await vehicles.UpdateAsync(vehicle);
    }
}