using System.Text.RegularExpressions;
using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;

namespace FleetManager.Services;

public interface IVehicleService
{
    Task<List<Vehicle>> GetByFleetAsync(int fleetId);
    Task<Vehicle> GetByIdAsync(int id);
    Task CreateAsync(Vehicle vehicle);
    Task UpdateAsync(Vehicle vehicle);
    Task UpdateMileageAsync(int id, int newMileage);
    Task DecommissionAsync(int id);
    Task DeleteAsync(int id);
    Task<List<Vehicle>> GetServiceDueAsync(int fleetId);
}

public class VehicleService(
    IVehicleRepository vehicles,
    IRepository<Fleet> fleets,
    IDriverRepository drivers,
    TimeProvider time) : IVehicleService
{
    public Task<List<Vehicle>> GetByFleetAsync(int fleetId) => vehicles.GetByFleetAsync(fleetId);

    public async Task<Vehicle> GetByIdAsync(int id) =>
        await vehicles.GetByIdAsync(id) ?? throw new NotFoundException($"Авто з Id {id} не знайдено.");

    public async Task CreateAsync(Vehicle vehicle)
    {
        var fleet = await fleets.GetByIdAsync(vehicle.FleetId)
            ?? throw new NotFoundException($"Автопарк з Id {vehicle.FleetId} не знайдено.");

        vehicle.PlateNumber = NormalizePlate(vehicle.PlateNumber);
        ValidatePlateFormat(vehicle.PlateNumber);
        ValidateYear(vehicle.Year);

        if (vehicle.Mileage < 0)
            throw new BusinessRuleException("Пробіг не може бути від'ємним.");
        if (vehicle.LastServiceMileage < 0 || vehicle.LastServiceMileage > vehicle.Mileage)
            throw new BusinessRuleException("Пробіг на останнє ТО не може перевищувати поточний пробіг.");

        if (await vehicles.CountByFleetAsync(fleet.Id) >= fleet.MaxVehicles)
            throw new BusinessRuleException(
                $"Автопарк «{fleet.Name}» заповнений: максимум {fleet.MaxVehicles} авто.");

        if (await vehicles.PlateExistsAsync(vehicle.PlateNumber))
            throw new BusinessRuleException($"Авто з номером {vehicle.PlateNumber} уже існує.");

        vehicle.Status = VehicleStatus.Active;
        await vehicles.AddAsync(vehicle);
    }

    public async Task UpdateAsync(Vehicle vehicle)
    {
        var existing = await GetByIdAsync(vehicle.Id);
        if (existing.Status == VehicleStatus.Decommissioned)
            throw new BusinessRuleException("Списане авто редагувати не можна.");

        var plate = NormalizePlate(vehicle.PlateNumber);
        ValidatePlateFormat(plate);
        ValidateYear(vehicle.Year);

        if (await vehicles.PlateExistsAsync(plate, vehicle.Id))
            throw new BusinessRuleException($"Авто з номером {plate} уже існує.");

        existing.Brand = vehicle.Brand;
        existing.Model = vehicle.Model;
        existing.PlateNumber = plate;
        existing.Year = vehicle.Year;
        await vehicles.UpdateAsync(existing);
    }

    public async Task UpdateMileageAsync(int id, int newMileage)
    {
        var vehicle = await GetByIdAsync(id);

        if (vehicle.Status == VehicleStatus.Decommissioned)
            throw new BusinessRuleException("Не можна змінювати пробіг списаного авто.");
        if (newMileage < vehicle.Mileage)
            throw new BusinessRuleException(
                $"Новий пробіг ({newMileage} км) не може бути меншим за поточний ({vehicle.Mileage} км).");
        if (newMileage > Rules.MaxMileage)
            throw new BusinessRuleException($"Пробіг не може перевищувати {Rules.MaxMileage} км.");

        vehicle.Mileage = newMileage;
        await vehicles.UpdateAsync(vehicle);
    }

    public async Task DecommissionAsync(int id)
    {
        var vehicle = await GetByIdAsync(id);
        if (vehicle.Status == VehicleStatus.Decommissioned)
            throw new BusinessRuleException("Авто вже списане.");

        var driver = await drivers.GetByVehicleAsync(id);
        if (driver is not null)
        {
            driver.VehicleId = null;
            await drivers.UpdateAsync(driver);
        }

        vehicle.Status = VehicleStatus.Decommissioned;
        await vehicles.UpdateAsync(vehicle);
    }

    public async Task DeleteAsync(int id)
    {
        var vehicle = await GetByIdAsync(id);
        if (vehicle.Status != VehicleStatus.Decommissioned)
            throw new BusinessRuleException("Видалити можна лише списане авто.");

        await vehicles.DeleteAsync(vehicle);
    }

    public async Task<List<Vehicle>> GetServiceDueAsync(int fleetId) =>
        (await vehicles.GetByFleetAsync(fleetId)).Where(v => v.NeedsService).ToList();

    private static string NormalizePlate(string plate) => plate.Trim().ToUpperInvariant();

    private static void ValidatePlateFormat(string plate)
    {
        if (!Regex.IsMatch(plate, Rules.PlatePattern))
            throw new BusinessRuleException("Номерний знак має формат АА0000АА (літери кирилиці).");
    }

    private void ValidateYear(int year)
    {
        var current = time.GetLocalNow().Year;
        if (year < Rules.MinVehicleYear || year > current)
            throw new BusinessRuleException($"Рік випуску має бути від {Rules.MinVehicleYear} до {current}.");
    }
}