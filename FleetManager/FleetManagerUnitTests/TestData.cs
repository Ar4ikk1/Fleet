using FleetManager.Models;

namespace FleetManagerUnitTests;

public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public static class TestData
{
    public static readonly DateOnly Today = new(2026, 6, 15);
    public static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
    public const int CurrentYear = 2026;

    public static TimeProvider Time() => new FixedTimeProvider(Now);

    public static Fleet MakeFleet(int id = 1, int max = 5) => new()
    {
        Id = id,
        Name = "Київський",
        City = "Київ",
        MaxVehicles = max
    };

    public static Vehicle MakeVehicle(
        int id = 1,
        int fleetId = 1,
        VehicleStatus status = VehicleStatus.Active,
        int mileage = 1000,
        int lastService = 0,
        LicenseCategory category = LicenseCategory.B,
        string plate = "АА1234ВВ",
        int year = 2020) => new()
    {
        Id = id,
        FleetId = fleetId,
        Brand = "Toyota",
        Model = "Camry",
        PlateNumber = plate,
        Year = year,
        Category = category,
        Mileage = mileage,
        LastServiceMileage = lastService,
        Status = status
    };

    public static Driver MakeDriver(
        int id = 1,
        int fleetId = 1,
        LicenseCategory category = LicenseCategory.B,
        DateOnly? expiry = null,
        int? vehicleId = null,
        string license = "ВХС123456") => new()
    {
        Id = id,
        FleetId = fleetId,
        FullName = "Іваненко Іван Іванович",
        LicenseNumber = license,
        LicenseCategory = category,
        LicenseExpiry = expiry ?? Today.AddYears(1),
        VehicleId = vehicleId
    };

    public static MaintenanceRecord MakeRecord(
        int id = 1,
        int vehicleId = 1,
        DateOnly? date = null,
        decimal cost = 1500m,
        bool completed = false) => new()
    {
        Id = id,
        VehicleId = vehicleId,
        ScheduledDate = date ?? Today,
        Description = "Заміна масла",
        Cost = cost,
        IsCompleted = completed
    };
}