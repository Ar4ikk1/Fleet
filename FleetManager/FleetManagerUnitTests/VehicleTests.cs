using FleetManager.Models;

namespace FleetManagerUnitTests;

public class VehicleTests
{
    [Theory]
    [InlineData(14999, 0, VehicleStatus.Active, false)]
    [InlineData(15000, 0, VehicleStatus.Active, true)]
    [InlineData(15001, 0, VehicleStatus.Active, true)]
    [InlineData(30000, 15000, VehicleStatus.Active, true)]
    [InlineData(30000, 15001, VehicleStatus.Active, false)]
    [InlineData(50000, 0, VehicleStatus.Decommissioned, false)]
    public void NeedsService_DependsOnIntervalAndStatus(int mileage, int lastService, VehicleStatus status, bool expected)
    {
        var vehicle = TestData.MakeVehicle(status: status, mileage: mileage, lastService: lastService);

        var result = vehicle.NeedsService;

        Assert.Equal(expected, result);
    }
}