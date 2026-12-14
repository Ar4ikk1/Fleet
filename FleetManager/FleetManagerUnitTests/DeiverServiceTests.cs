using FleetManager;
using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Repositories;
using FleetManager.Services;
using Moq;

namespace FleetManagerUnitTests;

public class DriverServiceTests
{
    private readonly Mock<IDriverRepository> _drivers = new();
    private readonly Mock<IVehicleRepository> _vehicles = new();
    private readonly Mock<IRepository<Fleet>> _fleets = new();
    private readonly DriverService _sut;

    public DriverServiceTests()
    {
        _sut = new DriverService(_drivers.Object, _vehicles.Object, _fleets.Object, TestData.Time());
        _fleets.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeFleet());
    }

    private void Setup(Driver driver, Vehicle vehicle)
    {
        _drivers.Setup(r => r.GetByIdAsync(driver.Id)).ReturnsAsync(driver);
        _vehicles.Setup(r => r.GetByIdAsync(vehicle.Id)).ReturnsAsync(vehicle);
    }

    private static Driver NewDriver(DateOnly? expiry = null, string license = "ВХС123456") => new()
    {
        FleetId = 1,
        FullName = "Петренко Петро",
        LicenseNumber = license,
        LicenseCategory = LicenseCategory.B,
        LicenseExpiry = expiry ?? TestData.Today.AddYears(1),
        VehicleId = 5
    };

    [Fact]
    public async Task CreateAsync_ValidDriver_AddsUnassignedDriver()
    {
        var driver = NewDriver();

        await _sut.CreateAsync(driver);

        Assert.Null(driver.VehicleId);
        _drivers.Verify(r => r.AddAsync(driver), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_LicenseNumber_NormalizedToUpperCase()
    {
        var driver = NewDriver(license: " вхс123456 ");

        await _sut.CreateAsync(driver);

        Assert.Equal("ВХС123456", driver.LicenseNumber);
    }

    [Fact]
    public async Task CreateAsync_ExpiredLicense_Throws()
    {
        var driver = NewDriver(expiry: TestData.Today.AddDays(-1));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(driver));

        Assert.Contains("прострочене", ex.Message);
        _drivers.Verify(r => r.AddAsync(It.IsAny<Driver>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_LicenseExpiresToday_Succeeds()
    {
        var driver = NewDriver(expiry: TestData.Today);

        await _sut.CreateAsync(driver);

        _drivers.Verify(r => r.AddAsync(driver), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DuplicateLicense_Throws()
    {
        _drivers.Setup(r => r.LicenseExistsAsync("ВХС123456", null)).ReturnsAsync(true);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewDriver()));
    }

    [Fact]
    public async Task AssignAsync_ValidPair_SetsVehicle()
    {
        var driver = TestData.MakeDriver(id: 1);
        var vehicle = TestData.MakeVehicle(id: 10);
        Setup(driver, vehicle);

        await _sut.AssignAsync(1, 10);

        Assert.Equal(10, driver.VehicleId);
        _drivers.Verify(r => r.UpdateAsync(driver), Times.Once);
    }

    [Fact]
    public async Task AssignAsync_CategoryMismatch_Throws()
    {
        var driver = TestData.MakeDriver(id: 1, category: LicenseCategory.B);
        var vehicle = TestData.MakeVehicle(id: 10, category: LicenseCategory.C);
        Setup(driver, vehicle);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AssignAsync(1, 10));

        Assert.Contains("Категорія", ex.Message);
        Assert.Null(driver.VehicleId);
    }

    [Fact]
    public async Task AssignAsync_ExpiredLicense_Throws()
    {
        var driver = TestData.MakeDriver(id: 1, expiry: TestData.Today.AddDays(-1));
        Setup(driver, TestData.MakeVehicle(id: 10));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AssignAsync(1, 10));
    }

    [Fact]
    public async Task AssignAsync_DriverAlreadyAssigned_Throws()
    {
        var driver = TestData.MakeDriver(id: 1, vehicleId: 99);
        Setup(driver, TestData.MakeVehicle(id: 10));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AssignAsync(1, 10));
    }

    [Fact]
    public async Task AssignAsync_VehicleAlreadyHasDriver_Throws()
    {
        var driver = TestData.MakeDriver(id: 1);
        Setup(driver, TestData.MakeVehicle(id: 10));
        _drivers.Setup(r => r.GetByVehicleAsync(10)).ReturnsAsync(TestData.MakeDriver(id: 2, vehicleId: 10));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AssignAsync(1, 10));

        Assert.Contains("вже закріплений", ex.Message);
    }

    [Fact]
    public async Task AssignAsync_VehicleInMaintenance_Throws()
    {
        var driver = TestData.MakeDriver(id: 1);
        Setup(driver, TestData.MakeVehicle(id: 10, status: VehicleStatus.InMaintenance));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AssignAsync(1, 10));
    }

    [Fact]
    public async Task AssignAsync_DifferentFleets_Throws()
    {
        var driver = TestData.MakeDriver(id: 1, fleetId: 1);
        Setup(driver, TestData.MakeVehicle(id: 10, fleetId: 2));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AssignAsync(1, 10));
    }

    [Fact]
    public async Task UnassignAsync_AssignedDriver_ClearsVehicle()
    {
        var driver = TestData.MakeDriver(id: 1, vehicleId: 10);
        _drivers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(driver);

        await _sut.UnassignAsync(1);

        Assert.Null(driver.VehicleId);
        _drivers.Verify(r => r.UpdateAsync(driver), Times.Once);
    }

    [Fact]
    public async Task UnassignAsync_FreeDriver_Throws()
    {
        _drivers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeDriver(id: 1));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UnassignAsync(1));
    }

    [Fact]
    public async Task UpdateAsync_NewExpiry_UpdatesDriver()
    {
        var existing = TestData.MakeDriver(id: 1);
        _drivers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        var newExpiry = TestData.Today.AddYears(3);
        var changes = TestData.MakeDriver(id: 1, expiry: newExpiry);

        await _sut.UpdateAsync(changes);

        Assert.Equal(newExpiry, existing.LicenseExpiry);
        _drivers.Verify(r => r.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ExpiryInPast_Throws()
    {
        _drivers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeDriver(id: 1));
        var changes = TestData.MakeDriver(id: 1, expiry: TestData.Today.AddDays(-1));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(changes));

        _drivers.Verify(r => r.UpdateAsync(It.IsAny<Driver>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_LicenseUsedByAnotherDriver_Throws()
    {
        _drivers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeDriver(id: 1));
        _drivers.Setup(r => r.LicenseExistsAsync("ВХС111111", 1)).ReturnsAsync(true);
        var changes = TestData.MakeDriver(id: 1, license: "ВХС111111");

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(changes));
    }

    [Fact]
    public async Task UpdateAsync_CategoryConflictsWithAssignedVehicle_Throws()
    {
        var existing = TestData.MakeDriver(id: 1, category: LicenseCategory.B, vehicleId: 10);
        _drivers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _vehicles.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(TestData.MakeVehicle(id: 10, category: LicenseCategory.B));
        var changes = TestData.MakeDriver(id: 1, category: LicenseCategory.C);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(changes));

        Assert.Contains("відкріпіть", ex.Message);
        Assert.Equal(LicenseCategory.B, existing.LicenseCategory);
    }

    [Fact]
    public async Task DeleteAsync_AssignedDriver_Throws()
    {
        _drivers.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.MakeDriver(id: 1, vehicleId: 10));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteAsync(1));

        _drivers.Verify(r => r.DeleteAsync(It.IsAny<Driver>()), Times.Never);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(Rules.LicenseWarningDays, true)]
    [InlineData(Rules.LicenseWarningDays + 1, false)]
    public async Task GetExpiringLicensesAsync_RespectsWindowBoundaries(int daysFromToday, bool expectedIncluded)
    {
        var driver = TestData.MakeDriver(expiry: TestData.Today.AddDays(daysFromToday));
        _drivers.Setup(r => r.GetByFleetAsync(1)).ReturnsAsync(new List<Driver> { driver });

        var result = await _sut.GetExpiringLicensesAsync(1);

        if (expectedIncluded)
            Assert.Contains(driver, result);
        else
            Assert.DoesNotContain(driver, result);

        if (!expectedIncluded)
            Assert.Empty(result);
    }
}