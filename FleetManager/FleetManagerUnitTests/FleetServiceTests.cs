using FleetManager;
using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;
using FleetManager.Services;
using Moq;

namespace FleetManagerUnitTests;

public class FleetServiceTests
{
    private readonly Mock<IRepository<Fleet>> _fleets = new();
    private readonly Mock<IVehicleRepository> _vehicles = new();
    private readonly Mock<IDriverRepository> _drivers = new();
    private readonly FleetService _sut;

    public FleetServiceTests()
    {
        _sut = new FleetService(_fleets.Object, _vehicles.Object, _drivers.Object);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingFleet_ReturnsSameInstance()
    {
        var fleet = TestData.MakeFleet();
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(fleet);

        var result = await _sut.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Same(fleet, result);
    }

    [Fact]
    public async Task GetByIdAsync_MissingFleet_ThrowsNotFound()
    {
        _fleets.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Fleet?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(99));
    }

    [Fact]
    public async Task CreateAsync_ValidCapacity_AddsFleet()
    {
        var fleet = TestData.MakeFleet(max: 10);

        await _sut.CreateAsync(fleet);

        _fleets.Verify(r => r.AddAsync(fleet), Times.Once);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500)]
    public async Task CreateAsync_BoundaryCapacity_Succeeds(int capacity)
    {
        var fleet = TestData.MakeFleet(max: capacity);

        await _sut.CreateAsync(fleet);

        _fleets.Verify(r => r.AddAsync(fleet), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    [InlineData(-5)]
    public async Task CreateAsync_CapacityOutOfRange_Throws(int capacity)
    {
        var fleet = TestData.MakeFleet(max: capacity);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(fleet));

        _fleets.Verify(r => r.AddAsync(It.IsAny<Fleet>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_CapacityBelowVehicleCount_Throws()
    {
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeFleet(max: 5));
        _vehicles.Setup(r => r.CountByFleetAsync(1)).ReturnsAsync(3);
        var changes = TestData.MakeFleet(max: 2);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(changes));

        Assert.Contains("3", ex.Message);
        _fleets.Verify(r => r.UpdateAsync(It.IsAny<Fleet>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_CapacityEqualToVehicleCount_Updates()
    {
        var existing = TestData.MakeFleet(max: 5);
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _vehicles.Setup(r => r.CountByFleetAsync(1)).ReturnsAsync(3);
        var changes = TestData.MakeFleet(max: 3);
        changes.Name = "Оновлений";

        await _sut.UpdateAsync(changes);

        Assert.Equal(3, existing.MaxVehicles);
        Assert.Equal("Оновлений", existing.Name);
        _fleets.Verify(r => r.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_FleetWithVehicles_Throws()
    {
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeFleet());
        _vehicles.Setup(r => r.CountByFleetAsync(1)).ReturnsAsync(1);
        _drivers.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Driver>());

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteAsync(1));

        _fleets.Verify(r => r.DeleteAsync(It.IsAny<Fleet>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_EmptyFleet_Deletes()
    {
        var fleet = TestData.MakeFleet();
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(fleet);
        _vehicles.Setup(r => r.CountByFleetAsync(1)).ReturnsAsync(0);
        _drivers.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Driver>());

        await _sut.DeleteAsync(1);

        _fleets.Verify(r => r.DeleteAsync(fleet), Times.Once);
    }

    [Fact]
    public async Task GetStatisticsAsync_CalculatesAllValues()
    {
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeFleet(max: 5));
        _vehicles.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Vehicle>
        {
            TestData.MakeVehicle(1, mileage: 20000, lastService: 0),
            TestData.MakeVehicle(2, status: VehicleStatus.InMaintenance, mileage: 10000, lastService: 5000),
            TestData.MakeVehicle(3, mileage: 3000, lastService: 0)
        });
        _drivers.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Driver>
        {
            TestData.MakeDriver(1, vehicleId: 1),
            TestData.MakeDriver(2, license: "ВХС222222")
        });

        var stats = await _sut.GetStatisticsAsync(1);

        Assert.Equal(3, stats.TotalVehicles);
        Assert.Equal(2, stats.ActiveVehicles);
        Assert.Equal(1, stats.InMaintenanceVehicles);
        Assert.Equal(1, stats.VehiclesNeedingService);
        Assert.Equal(11000.0, stats.AverageMileage);
        Assert.Equal(2, stats.FreeSlots);
        Assert.Equal(1, stats.DriversWithoutVehicle);
        Assert.InRange(stats.AverageMileage, 0, Rules.MaxMileage);
    }

    [Fact]
    public async Task GetStatisticsAsync_EmptyFleet_ReturnsZerosAndAllSlotsFree()
    {
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeFleet(max: 4));
        _vehicles.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Vehicle>());
        _drivers.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Driver>());

        var stats = await _sut.GetStatisticsAsync(1);

        Assert.Equal(0, stats.TotalVehicles);
        Assert.Equal(0.0, stats.AverageMileage);
        Assert.Equal(4, stats.FreeSlots);
    }
}