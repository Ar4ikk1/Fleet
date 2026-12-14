using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;

namespace FleetManager.Services;

public interface IDriverService
{
    Task<List<Driver>> GetByFleetAsync(int fleetId);
    Task<Driver> GetByIdAsync(int id);
    Task CreateAsync(Driver driver);
    Task UpdateAsync(Driver driver);
    Task DeleteAsync(int id);
    Task AssignAsync(int driverId, int vehicleId);
    Task UnassignAsync(int driverId);
    Task<List<Driver>> GetExpiringLicensesAsync(int fleetId);
}

public class DriverService(
    IDriverRepository drivers,
    IVehicleRepository vehicles,
    IRepository<Fleet> fleets,
    TimeProvider time) : IDriverService
{
    public Task<List<Driver>> GetByFleetAsync(int fleetId) => drivers.GetByFleetAsync(fleetId);

    public async Task<Driver> GetByIdAsync(int id) =>
        await drivers.GetByIdAsync(id) ?? throw new NotFoundException($"Водія з Id {id} не знайдено.");

    public async Task CreateAsync(Driver driver)
    {
        if (await fleets.GetByIdAsync(driver.FleetId) is null)
            throw new NotFoundException($"Автопарк з Id {driver.FleetId} не знайдено.");

        driver.LicenseNumber = driver.LicenseNumber.Trim().ToUpperInvariant();

        if (driver.LicenseExpiry < time.Today())
            throw new BusinessRuleException("Посвідчення водія прострочене.");
        if (await drivers.LicenseExistsAsync(driver.LicenseNumber))
            throw new BusinessRuleException($"Водій з посвідченням {driver.LicenseNumber} уже існує.");

        driver.VehicleId = null;
        await drivers.AddAsync(driver);
    }

    public async Task UpdateAsync(Driver driver)
    {
        var existing = await GetByIdAsync(driver.Id);
        var licenseNumber = driver.LicenseNumber.Trim().ToUpperInvariant();

        if (driver.LicenseExpiry < time.Today())
            throw new BusinessRuleException("Посвідчення водія прострочене.");
        if (await drivers.LicenseExistsAsync(licenseNumber, driver.Id))
            throw new BusinessRuleException($"Водій з посвідченням {licenseNumber} уже існує.");

        if (existing.VehicleId is not null && driver.LicenseCategory != existing.LicenseCategory)
        {
            var vehicle = await vehicles.GetByIdAsync(existing.VehicleId.Value);
            if (vehicle is not null && vehicle.Category != driver.LicenseCategory)
                throw new BusinessRuleException(
                    $"Не можна змінити категорію на {driver.LicenseCategory}: водій закріплений за авто категорії {vehicle.Category}. Спочатку відкріпіть водія.");
        }

        existing.FullName = driver.FullName;
        existing.LicenseNumber = licenseNumber;
        existing.LicenseCategory = driver.LicenseCategory;
        existing.LicenseExpiry = driver.LicenseExpiry;
        await drivers.UpdateAsync(existing);
    }

    public async Task DeleteAsync(int id)
    {
        var driver = await GetByIdAsync(id);
        if (driver.VehicleId is not null)
            throw new BusinessRuleException("Спочатку відкріпіть водія від авто.");

        await drivers.DeleteAsync(driver);
    }

    public async Task AssignAsync(int driverId, int vehicleId)
    {
        var driver = await GetByIdAsync(driverId);
        var vehicle = await vehicles.GetByIdAsync(vehicleId)
            ?? throw new NotFoundException($"Авто з Id {vehicleId} не знайдено.");

        if (driver.FleetId != vehicle.FleetId)
            throw new BusinessRuleException("Водій і авто мають належати до одного автопарку.");
        if (driver.VehicleId is not null)
            throw new BusinessRuleException("Водій уже закріплений за іншим авто.");
        if (vehicle.Status != VehicleStatus.Active)
            throw new BusinessRuleException("Закріпити водія можна лише за активним авто.");
        if (driver.LicenseExpiry < time.Today())
            throw new BusinessRuleException("Посвідчення водія прострочене.");
        if (driver.LicenseCategory != vehicle.Category)
            throw new BusinessRuleException(
                $"Категорія водія ({driver.LicenseCategory}) не відповідає категорії авто ({vehicle.Category}).");
        if (await drivers.GetByVehicleAsync(vehicleId) is not null)
            throw new BusinessRuleException("За цим авто вже закріплений інший водій.");

        driver.VehicleId = vehicleId;
        await drivers.UpdateAsync(driver);
    }

    public async Task UnassignAsync(int driverId)
    {
        var driver = await GetByIdAsync(driverId);
        if (driver.VehicleId is null)
            throw new BusinessRuleException("Водій не закріплений за жодним авто.");

        driver.VehicleId = null;
        await drivers.UpdateAsync(driver);
    }

    public async Task<List<Driver>> GetExpiringLicensesAsync(int fleetId)
    {
        var today = time.Today();
        var limit = today.AddDays(Rules.LicenseWarningDays);
        return (await drivers.GetByFleetAsync(fleetId))
            .Where(d => d.LicenseExpiry >= today && d.LicenseExpiry <= limit)
            .OrderBy(d => d.LicenseExpiry)
            .ToList();
    }
}