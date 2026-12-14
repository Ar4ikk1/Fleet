using FleetManager;
using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;
using FleetManager.Services;
using Moq;

namespace FleetManagerUnitTests;

public class VehicleServiceTests
{
    private readonly Mock<IVehicleRepository> _vehicles = new();
    private readonly Mock<IRepository<Fleet>> _fleets = new();
    private readonly Mock<IDriverRepository> _drivers = new();
    private readonly VehicleService _sut;

    public VehicleServiceTests()
    {
        _sut = new VehicleService(_vehicles.Object, _fleets.Object, _drivers.Object, TestData.Time());
    }

    private void SetupFleet(int max, int currentCount)
    {
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeFleet(max: max));
        _vehicles.Setup(r => r.CountByFleetAsync(1)).ReturnsAsync(currentCount);
    }

    private void SetupVehicle(Vehicle vehicle) =>
        _vehicles.Setup(r => r.GetByIdAsync(vehicle.Id)).ReturnsAsync(vehicle);

    private static Vehicle NewVehicle(
        string plate = "АА1234ВВ",
        int year = 2020,
        int mileage = 1000,
        int lastService = 0) => new()
    {
        FleetId = 1,
        Brand = "Toyota",
        Model = "Camry",
        PlateNumber = plate,
        Year = year,
        Category = LicenseCategory.B,
        Mileage = mileage,
        LastServiceMileage = lastService
    };

    [Fact]
    public async Task CreateAsync_ValidVehicle_AddsActiveVehicle()
    {
        SetupFleet(max: 3, currentCount: 0);
        var vehicle = NewVehicle();

        await _sut.CreateAsync(vehicle);

        Assert.Equal(VehicleStatus.Active, vehicle.Status);
        _vehicles.Verify(r => r.AddAsync(vehicle), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_LowercasePlate_NormalizesToUpperCase()
    {
        SetupFleet(max: 3, currentCount: 0);
        var vehicle = NewVehicle(plate: "  аа1234вв ");

        await _sut.CreateAsync(vehicle);

        Assert.Equal("АА1234ВВ", vehicle.PlateNumber);
    }

    [Theory]
    [InlineData("AA1234BB")]
    [InlineData("АА123ВВ")]
    [InlineData("АА12345ВВ")]
    [InlineData("ЯЯ1234ВВ")]
    [InlineData("1234АААА")]
    public async Task CreateAsync_InvalidPlateFormat_Throws(string plate)
    {
        SetupFleet(max: 3, currentCount: 0);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewVehicle(plate: plate)));

        Assert.Contains("формат", ex.Message);
        _vehicles.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_DuplicatePlate_Throws()
    {
        SetupFleet(max: 3, currentCount: 0);
        _vehicles.Setup(r => r.PlateExistsAsync("АА1234ВВ", null)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewVehicle()));

        Assert.Contains("уже існує", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_FleetIsFull_Throws()
    {
        SetupFleet(max: 2, currentCount: 2);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewVehicle()));

        Assert.Contains("заповнений", ex.Message);
        _vehicles.Verify(r => r.AddAsync(It.IsAny<Vehicle>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_OneSlotLeft_Succeeds()
    {
        SetupFleet(max: 2, currentCount: 1);
        var vehicle = NewVehicle();

        await _sut.CreateAsync(vehicle);

        _vehicles.Verify(r => r.AddAsync(vehicle), Times.Once);
    }

    [Theory]
    [InlineData(Rules.MinVehicleYear)]
    [InlineData(TestData.CurrentYear)]
    public async Task CreateAsync_BoundaryYear_Succeeds(int year)
    {
        SetupFleet(max: 3, currentCount: 0);
        var vehicle = NewVehicle(year: year);

        await _sut.CreateAsync(vehicle);

        _vehicles.Verify(r => r.AddAsync(vehicle), Times.Once);
    }

    [Theory]
    [InlineData(Rules.MinVehicleYear - 1)]
    [InlineData(TestData.CurrentYear + 1)]
    public async Task CreateAsync_YearOutOfRange_Throws(int year)
    {
        SetupFleet(max: 3, currentCount: 0);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewVehicle(year: year)));
    }

    [Fact]
    public async Task CreateAsync_LastServiceMileageAboveMileage_Throws()
    {
        SetupFleet(max: 3, currentCount: 0);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.CreateAsync(NewVehicle(mileage: 1000, lastService: 1001)));
    }

    [Fact]
    public async Task CreateAsync_LastServiceMileageEqualsMileage_Succeeds()
    {
        SetupFleet(max: 3, currentCount: 0);
        var vehicle = NewVehicle(mileage: 1000, lastService: 1000);

        await _sut.CreateAsync(vehicle);

        _vehicles.Verify(r => r.AddAsync(vehicle), Times.Once);
    }

    [Fact]
    public async Task UpdateMileageAsync_Increase_UpdatesMileage()
    {
        var vehicle = TestData.MakeVehicle(mileage: 1000);
        SetupVehicle(vehicle);

        await _sut.UpdateMileageAsync(1, 1500);

        Assert.Equal(1500, vehicle.Mileage);
        _vehicles.Verify(r => r.UpdateAsync(vehicle), Times.Once);
    }

    [Fact]
    public async Task UpdateMileageAsync_SameValue_Succeeds()
    {
        var vehicle = TestData.MakeVehicle(mileage: 1000);
        SetupVehicle(vehicle);

        await _sut.UpdateMileageAsync(1, 1000);

        Assert.Equal(1000, vehicle.Mileage);
    }

    [Fact]
    public async Task UpdateMileageAsync_Decrease_Throws()
    {
        var vehicle = TestData.MakeVehicle(mileage: 1000);
        SetupVehicle(vehicle);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateMileageAsync(1, 999));

        Assert.Contains("не може бути меншим", ex.Message);
        Assert.Equal(1000, vehicle.Mileage);
        _vehicles.Verify(r => r.UpdateAsync(It.IsAny<Vehicle>()), Times.Never);
    }

    [Fact]
    public async Task UpdateMileageAsync_DecommissionedVehicle_Throws()
    {
        SetupVehicle(TestData.MakeVehicle(status: VehicleStatus.Decommissioned));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateMileageAsync(1, 5000));
    }

    [Fact]
    public async Task DecommissionAsync_AssignedDriver_ReleasesDriver()
    {
        var vehicle = TestData.MakeVehicle();
        var driver = TestData.MakeDriver(vehicleId: 1);
        SetupVehicle(vehicle);
        _drivers.Setup(r => r.GetByVehicleAsync(1)).ReturnsAsync(driver);

        await _sut.DecommissionAsync(1);

        Assert.Equal(VehicleStatus.Decommissioned, vehicle.Status);
        Assert.NotEqual(VehicleStatus.Active, vehicle.Status);
        Assert.Null(driver.VehicleId);
        _drivers.Verify(r => r.UpdateAsync(driver), Times.Once);
    }

    [Fact]
    public async Task DecommissionAsync_NoDriver_DoesNotTouchDrivers()
    {
        var vehicle = TestData.MakeVehicle();
        SetupVehicle(vehicle);

        await _sut.DecommissionAsync(1);

        Assert.Equal(VehicleStatus.Decommissioned, vehicle.Status);
        _drivers.Verify(r => r.UpdateAsync(It.IsAny<Driver>()), Times.Never);
    }

    [Fact]
    public async Task DecommissionAsync_AlreadyDecommissioned_Throws()
    {
        SetupVehicle(TestData.MakeVehicle(status: VehicleStatus.Decommissioned));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DecommissionAsync(1));
    }

    [Fact]
    public async Task DeleteAsync_ActiveVehicle_Throws()
    {
        SetupVehicle(TestData.MakeVehicle());

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteAsync(1));

        _vehicles.Verify(r => r.DeleteAsync(It.IsAny<Vehicle>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_DecommissionedVehicle_Deletes()
    {
        var vehicle = TestData.MakeVehicle(status: VehicleStatus.Decommissioned);
        SetupVehicle(vehicle);

        await _sut.DeleteAsync(1);

        _vehicles.Verify(r => r.DeleteAsync(vehicle), Times.Once);
    }

    [Fact]
    public async Task GetServiceDueAsync_ReturnsOnlyVehiclesNeedingService()
    {
        _vehicles.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Vehicle>
        {
            TestData.MakeVehicle(1, mileage: 20000, lastService: 0),
            TestData.MakeVehicle(2, mileage: 100, lastService: 0),
            TestData.MakeVehicle(3, status: VehicleStatus.Decommissioned, mileage: 99999)
        });

        var due = await _sut.GetServiceDueAsync(1);

        Assert.IsType<List<Vehicle>>(due);
        var only = Assert.Single(due);
        Assert.Equal(1, only.Id);
        Assert.All(due, v => Assert.True(v.NeedsService));
    }
}