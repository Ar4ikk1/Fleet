namespace FleetManager;

public static class Rules
{
    public const int MinFleetCapacity = 1;
    public const int MaxFleetCapacity = 500;
    public const int MinVehicleYear = 1980;
    public const int MaxMileage = 5_000_000;
    public const int ServiceIntervalKm = 15000;
    public const int LicenseWarningDays = 30;
    public const string PlatePattern = "^[АВЕІКМНОРСТХ]{2}[0-9]{4}[АВЕІКМНОРСТХ]{2}$";
}

public static class TimeExtensions
{
    public static DateOnly Today(this TimeProvider time) =>
        DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}