using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;
using FleetManager.Services;
using Moq;

namespace FleetManagerUnitTests;

public class MaintenanceServiceTests
{
    private readonly Mock<IMaintenanceRepository> _records = new();
    private readonly Mock<IVehicleRepository> _vehicles = new();
    private readonly MaintenanceService _sut;

    public MaintenanceServiceTests()
    {
        _sut = new MaintenanceService(_records.Object, _vehicles.Object, TestData.Time());
    }

    private void SetupVehicle(Vehicle vehicle) =>
        _vehicles.Setup(r => r.GetByIdAsync(vehicle.Id)).ReturnsAsync(vehicle);

    private void SetupRecord(MaintenanceRecord record) =>
        _records.Setup(r => r.GetByIdAsync(record.Id)).ReturnsAsync(record);

    [Fact]
    public async Task ScheduleAsync_ValidRecord_PutsVehicleInMaintenance()
    {
        var vehicle = TestData.MakeVehicle();
        SetupVehicle(vehicle);
        var record = TestData.MakeRecord(date: TestData.Today.AddDays(3));

        await _sut.ScheduleAsync(record);

        Assert.Equal(VehicleStatus.InMaintenance, vehicle.Status);
        Assert.False(record.IsCompleted);
        _records.Verify(r => r.AddAsync(record), Times.Once);
        _vehicles.Verify(r => r.UpdateAsync(vehicle), Times.Once);
    }

    [Fact]
    public async Task ScheduleAsync_TodayDate_Succeeds()
    {
        SetupVehicle(TestData.MakeVehicle());
        var record = TestData.MakeRecord(date: TestData.Today);

        await _sut.ScheduleAsync(record);

        _records.Verify(r => r.AddAsync(record), Times.Once);
    }

    [Fact]
    public async Task ScheduleAsync_PastDate_Throws()
    {
        var vehicle = TestData.MakeVehicle();
        SetupVehicle(vehicle);
        var record = TestData.MakeRecord(date: TestData.Today.AddDays(-1));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.ScheduleAsync(record));

        Assert.Contains("минулому", ex.Message);
        Assert.Equal(VehicleStatus.Active, vehicle.Status);
        _records.Verify(r => r.AddAsync(It.IsAny<MaintenanceRecord>()), Times.Never);
    }

    [Fact]
    public async Task ScheduleAsync_OpenRecordExists_Throws()
    {
        SetupVehicle(TestData.MakeVehicle());
        _records.Setup(r => r.HasOpenAsync(1)).ReturnsAsync(true);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.ScheduleAsync(TestData.MakeRecord()));
    }

    [Fact]
    public async Task ScheduleAsync_DecommissionedVehicle_Throws()
    {
        SetupVehicle(TestData.MakeVehicle(status: VehicleStatus.Decommissioned));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.ScheduleAsync(TestData.MakeRecord()));
    }

    [Fact]
    public async Task ScheduleAsync_NegativeCost_Throws()
    {
        SetupVehicle(TestData.MakeVehicle());

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.ScheduleAsync(TestData.MakeRecord(cost: -1m)));
    }

    [Fact]
    public async Task ScheduleAsync_VehicleMissing_ThrowsNotFound()
    {
        _vehicles.Setup(r => r.GetByIdAsync(1)).ReturnsAsync((Vehicle?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.ScheduleAsync(TestData.MakeRecord()));
    }

    [Fact]
    public async Task CompleteAsync_ValidRecord_UpdatesVehicleAndRecord()
    {
        var vehicle = TestData.MakeVehicle(status: VehicleStatus.InMaintenance, mileage: 40000, lastService: 20000);
        var record = TestData.MakeRecord();
        SetupVehicle(vehicle);
        SetupRecord(record);

        await _sut.CompleteAsync(1, 2500m);

        Assert.True(record.IsCompleted);
        Assert.Equal((int?)40000, record.MileageAtService);
        Assert.Equal(2500m, record.Cost);
        Assert.Equal(40000, vehicle.LastServiceMileage);
        Assert.Equal(VehicleStatus.Active, vehicle.Status);
        Assert.False(vehicle.NeedsService);
    }

    [Fact]
    public async Task CompleteAsync_ZeroCost_Succeeds()
    {
        var vehicle = TestData.MakeVehicle(status: VehicleStatus.InMaintenance);
        var record = TestData.MakeRecord();
        SetupVehicle(vehicle);
        SetupRecord(record);

        await _sut.CompleteAsync(1, 0m);

        Assert.True(record.IsCompleted);
        Assert.Equal(0m, record.Cost);
    }

    [Fact]
    public async Task CompleteAsync_NegativeCost_Throws()
    {
        var record = TestData.MakeRecord();
        SetupRecord(record);
        SetupVehicle(TestData.MakeVehicle(status: VehicleStatus.InMaintenance));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CompleteAsync(1, -0.01m));

        Assert.False(record.IsCompleted);
    }

    [Fact]
    public async Task CompleteAsync_AlreadyCompleted_Throws()
    {
        SetupRecord(TestData.MakeRecord(completed: true));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CompleteAsync(1, 100m));

        Assert.Contains("вже завершено", ex.Message);
        _vehicles.Verify(r => r.UpdateAsync(It.IsAny<Vehicle>()), Times.Never);
    }

    [Fact]
    public async Task CompleteAsync_RecordMissing_ThrowsNotFound()
    {
        _records.Setup(r => r.GetByIdAsync(77)).ReturnsAsync((MaintenanceRecord?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CompleteAsync(77, 100m));
    }
}