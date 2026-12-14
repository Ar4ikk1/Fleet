using OpenQA.Selenium;

namespace FleetManagerUiTests;

public class FleetUiTests(AppFixture app) : UiTestBase(app), IClassFixture<AppFixture>
{
    [Fact]
    public void CreateFleet_ValidData_ShowsSuccessAndAppearsInList()
    {
        var name = UniqueName("Парк");

        Open("/Fleets");
        Click(By.Id("btn-create-fleet"));
        Wait.Until(d => d.Url.Contains("/Fleets/Create"));

        Type(By.Id("Name"), name);
        Type(By.Id("City"), "Львів");
        Type(By.Id("MaxVehicles"), "25");
        Click(By.Id("btn-save"));

        Assert.Equal("Автопарк створено.", SuccessText());
        var cells = WaitFor(FleetRow(name)).FindElements(By.TagName("td"))
            .Select(c => c.Text.Trim()).ToList();
        Assert.Equal("Львів", cells[1]);
        Assert.Equal("25", cells[2]);
    }
    
    [Theory]
    [InlineData("0", false)]
    [InlineData("1", true)]
    [InlineData("500", true)]
    [InlineData("501", false)]
    public void FleetCapacity_Boundaries_AreValidated(string capacity, bool accepted)
    {
        var name = UniqueName("Межа");

        Open("/Fleets/Create");
        Type(By.Id("Name"), name);
        Type(By.Id("City"), "Одеса");
        Type(By.Id("MaxVehicles"), capacity);
        Click(By.Id("btn-save"));

        if (accepted)
        {
            Assert.Equal("Автопарк створено.", SuccessText());
            Assert.Single(Driver.FindElements(FleetRow(name)));
        }
        else
        {
            Assert.Contains("від 1 до 500", FieldError("MaxVehicles"));
            Assert.Contains("/Fleets/Create", Driver.Url);

            Open("/Fleets");
            WaitFor(By.Id("btn-create-fleet"));
            Assert.Empty(Driver.FindElements(FleetRow(name)));
        }
    }
    
    [Fact]
    public void CreateVehicle_LowercasePlate_IsNormalizedToUppercase()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var plate = NewPlate();

        Open($"/Vehicles/Create?fleetId={fleetId}");
        FillVehicleForm("Skoda", "Octavia", plate.ToLowerInvariant(), 2021, "C", 12000, 5000);
        Click(By.Id("btn-save"));

        Assert.Equal("Авто додано.", SuccessText());
        var row = WaitFor(VehicleRow(plate));
        Assert.Contains("Skoda Octavia", row.Text);
        Assert.Equal("2021", row.FindElement(By.CssSelector("td:nth-child(3)")).Text.Trim());
        Assert.Equal("C", row.FindElement(By.CssSelector("td:nth-child(4)")).Text.Trim());
        Assert.Contains("12000", row.FindElement(By.CssSelector("td:nth-child(5)")).Text);
        Assert.Empty(row.FindElements(By.CssSelector(".badge-service")));
    }
    
    [Fact]
    public void CreateVehicle_LatinPlate_ShowsFormatErrorAndKeepsFormData()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));

        Open($"/Vehicles/Create?fleetId={fleetId}");
        FillVehicleForm("Renault", "Logan", "AA1234BB", 2019, "B", 1000, 0);
        Click(By.Id("btn-save"));

        Assert.Contains("Номерний знак має формат", ValidationSummary());
        Assert.Contains("/Vehicles/Create", Driver.Url);
        Assert.Equal("Renault", WaitFor(By.Id("Brand")).GetAttribute("value"));

        OpenVehicles(fleetId);
        Assert.Equal("В автопарку ще немає авто.", WaitFor(By.Id("empty-message")).Text.Trim());
    }
    
    [Fact]
    public void UpdateMileage_EnforcesRules_AndUpdatesTable()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var plate = NewPlate();
        AddVehicle(fleetId, plate, mileage: 10000);
        OpenVehicles(fleetId);

        SetMileage(plate, 10000);                    
        Assert.Equal("Пробіг оновлено.", SuccessText());

        SetMileage(plate, 9999);                     
        Assert.Contains("не може бути меншим за поточний (10000 км)", ErrorText());

        SetMileage(plate, 5_000_001);                 
        Assert.Contains("не може перевищувати 5000000 км", ErrorText());

        SetMileage(plate, 10500);                   
        Assert.Equal("Пробіг оновлено.", SuccessText());
        Assert.Contains("10500", WaitFor(VehicleRow(plate)).FindElement(By.CssSelector("td:nth-child(5)")).Text);
    }
    
    [Fact]
    public void CreateDriver_LicenseExpiryBoundary_YesterdayRejectedTodayAccepted()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var rejected = UniqueName("Водій");
        var accepted = UniqueName("Водій");
        var license = NewLicense();

        Open($"/Drivers/Create?fleetId={fleetId}");
        FillDriverForm(rejected, NewLicense(), "B", Today.AddDays(-1));
        Click(By.Id("btn-save"));
        Assert.Contains("Посвідчення водія прострочене", ValidationSummary());

        Open($"/Drivers/Create?fleetId={fleetId}");
        FillDriverForm(accepted, license.ToLowerInvariant(), "B", Today);
        Click(By.Id("btn-save"));
        Assert.Equal("Водія додано.", SuccessText());

        var row = WaitFor(DriverRow(accepted));
        Assert.Contains(license, row.Text);                         
        Assert.Contains(Today.ToString("dd.MM.yyyy"), row.Text);
        Assert.Empty(Driver.FindElements(DriverRow(rejected)));
    }
    
    [Theory]
    [InlineData(14999, false)]
    [InlineData(15000, true)]
    public void ServiceBadge_AppearsExactlyAtServiceInterval(int mileage, bool badgeExpected)
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var plate = NewPlate();
        AddVehicle(fleetId, plate, mileage: mileage, lastService: 0);

        OpenVehicles(fleetId);
        var row = WaitFor(VehicleRow(plate));
        Assert.Equal(badgeExpected ? 1 : 0, row.FindElements(By.CssSelector(".badge-service")).Count);

        Click(By.LinkText("Потребують ТО"));
        Wait.Until(d => d.Url.Contains("ServiceDue"));
        WaitFor(By.CssSelector("#service-due-table, #empty-message"));

        var listed = Driver.FindElements(
            By.XPath($"//table[@id='service-due-table']//td[normalize-space()='{plate}']")).Count == 1;
        Assert.Equal(badgeExpected, listed);
        if (!badgeExpected)
            Assert.Equal("Усі авто обслуговані вчасно.", WaitFor(By.Id("empty-message")).Text.Trim());
    }
    
    [Fact]
    public void ServiceCycle_FromBadgeToCompletedMaintenance_UpdatesVehicleAndFleetStats()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var plate = NewPlate();
        AddVehicle(fleetId, plate, mileage: 20000, lastService: 0);
        
        OpenVehicles(fleetId);
        Assert.Single(WaitFor(VehicleRow(plate)).FindElements(By.CssSelector(".badge-service")));
        
        Click(By.LinkText("Потребують ТО"));
        var dueRow = WaitFor(By.XPath($"//table[@id='service-due-table']//tr[td[normalize-space()='{plate}']]"));
        Assert.Contains("20000", dueRow.Text);
        
        ClickIn(By.XPath($"//table[@id='service-due-table']//tr[td[normalize-space()='{plate}']]"), "a.btn-primary");
        ScheduleMaintenance("Заміна масла та фільтрів", 1500);
        var maintenanceUrl = Driver.Url;

        Assert.NotNull(WaitFor(By.Id("complete-card")));
        Assert.Contains("Очікує завершення", WaitFor(By.Id("maintenance-table")).Text);
        Assert.Equal("20000 км", WaitFor(By.Id("mileage-at-service")).Text.Trim());
        
        Assert.Equal("1", Stat(fleetId, "stat-maintenance"));
        Assert.Equal("0", Stat(fleetId, "stat-active"));
        
        Driver.Navigate().GoToUrl(maintenanceUrl);
        Type(By.Id("service-cost"), "1750");
        Click(By.CssSelector(".btn-complete"));
        Assert.Equal("ТО завершено.", SuccessText());

        var table = WaitFor(By.Id("maintenance-table")).Text;
        Assert.Contains("1750.00", table);
        Assert.Contains("20000", table);
        Assert.Contains("Завершено", table);
        Assert.Empty(Driver.FindElements(By.Id("complete-card")));
        
        OpenVehicles(fleetId);
        Assert.Empty(WaitFor(VehicleRow(plate)).FindElements(By.CssSelector(".badge-service")));
        Assert.Equal("1", Stat(fleetId, "stat-active"));
        Assert.Equal("0", Stat(fleetId, "stat-maintenance"));
        Assert.Equal("0", Stat(fleetId, "stat-service-due"));
    }
    
    [Fact]
    public void DriverAssignment_BusinessRulesAcrossScreens()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var plateB = NewPlate();
        var plateC = NewPlate();
        AddVehicle(fleetId, plateB, "B");
        AddVehicle(fleetId, plateC, "C");

        var first = UniqueName("Водій");
        var second = UniqueName("Водій");
        AddDriver(fleetId, first, "B", Today.AddYears(1));
        AddDriver(fleetId, second, "B", Today.AddYears(1));
        
        OpenDrivers(fleetId);
        AssignDriver(first, $"{plateC} (C)");
        Assert.Contains("Категорія водія (B) не відповідає категорії авто (C)", ErrorText());
        Assert.Equal("—", WaitFor(DriverRow(first)).FindElement(By.CssSelector(".driver-vehicle")).Text.Trim());
        
        AssignDriver(first, $"{plateB} (B)");
        Assert.Equal("Водія закріплено за авто.", SuccessText());
        var row = WaitFor(DriverRow(first));
        Assert.Contains(plateB, row.FindElement(By.CssSelector(".driver-vehicle")).Text);
        Assert.Single(row.FindElements(By.CssSelector(".btn-unassign")));
        Assert.Empty(row.FindElements(By.CssSelector(".btn-assign")));
        
        AssignDriver(second, $"{plateB} (B)");
        Assert.Contains("За цим авто вже закріплений інший водій", ErrorText());
        
        ClickIn(DriverRow(first), ".btn-edit-driver");
        Wait.Until(d => d.Url.Contains("/Drivers/Edit"));
        Choose(By.Id("LicenseCategory"), "D");
        Click(By.Id("btn-save"));
        Assert.Contains("Не можна змінити категорію на D", ValidationSummary());
        
        OpenDrivers(fleetId);
        ClickIn(DriverRow(first), ".btn-unassign");
        Assert.Equal("Водія відкріплено.", SuccessText());
        ClickIn(DriverRow(first), ".btn-delete-driver");
        Assert.Equal("Водія видалено.", SuccessText());
        Assert.Empty(Driver.FindElements(DriverRow(first)));
        Assert.Single(Driver.FindElements(DriverRow(second)));
    }
    
    [Fact]
    public void FleetLifecycle_CapacityLimit_AndDeletionOrder()
    {
        var fleetName = UniqueName("Малий");
        var fleetId = CreateFleet(fleetName, capacity: 1);
        var first = NewPlate();
        var second = NewPlate();
        AddVehicle(fleetId, first);
        
        Open($"/Vehicles/Create?fleetId={fleetId}");
        FillVehicleForm("Honda", "Civic", second, 2018, "B", 500, 0);
        Click(By.Id("btn-save"));
        Assert.Contains($"Автопарк «{fleetName}» заповнений: максимум 1 авто.", ValidationSummary());

        OpenVehicles(fleetId);
        WaitFor(By.Id("vehicles-table"));
        Assert.Single(Driver.FindElements(By.CssSelector("#vehicles-table tbody tr")));
        Assert.Contains("1 з 1", WaitFor(By.TagName("main")).Text);
        
        Open("/Fleets");
        ClickIn(FleetRow(fleetName), ".btn-delete-fleet");
        Assert.Contains("Не можна видалити автопарк, у якому є авто або водії", ErrorText());
        Assert.Single(Driver.FindElements(FleetRow(fleetName)));

        OpenVehicles(fleetId);
        ClickIn(VehicleRow(first), ".btn-decommission");
        Assert.Equal("Авто списано.", SuccessText());
        var row = WaitFor(VehicleRow(first));
        Assert.Empty(row.FindElements(By.CssSelector(".btn-decommission")));
        Assert.Empty(row.FindElements(By.CssSelector(".mileage-form")));

        ClickIn(VehicleRow(first), ".btn-delete-vehicle");
        Assert.Equal("Авто видалено.", SuccessText());
        
        Open("/Fleets");
        ClickIn(FleetRow(fleetName), ".btn-delete-fleet");
        Assert.Equal("Автопарк видалено.", SuccessText());
        Assert.Empty(Driver.FindElements(FleetRow(fleetName)));
    }
    
    [Fact]
    public void ExpiringLicenses_ListsOnlyWithinWarningWindow_SortedByDate()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var in30 = UniqueName("Через30");
        var in31 = UniqueName("Через31");
        var today = UniqueName("Сьогодні");

        AddDriver(fleetId, in30, "B", Today.AddDays(30));    
        AddDriver(fleetId, in31, "B", Today.AddDays(31));   
        AddDriver(fleetId, today, "B", Today);               

        OpenDrivers(fleetId);
        Click(By.LinkText("Посвідчення, що спливають"));
        WaitFor(By.Id("expiring-table"));

        var names = Driver.FindElements(By.CssSelector("#expiring-table tbody tr td:first-child"))
            .Select(c => c.Text.Trim()).ToList();
        Assert.Equal([today, in30], names);                


        var otherFleet = CreateFleet(UniqueName("Інший"));
        AddDriver(otherFleet, UniqueName("Далекий"), "B", Today.AddDays(31));
        Open($"/Drivers/ExpiringLicenses?fleetId={otherFleet}");
        Assert.Equal("Найближчим часом посвідчення не спливають.", WaitFor(By.Id("empty-message")).Text.Trim());
        Assert.Empty(Driver.FindElements(By.Id("expiring-table")));
    }
    
    [Fact]
    public void CompleteMaintenance_ForDecommissionedVehicle_DoesNotReactivateIt()
    {
        var fleetId = CreateFleet(UniqueName("Парк"));
        var plate = NewPlate();
        AddVehicle(fleetId, plate, mileage: 3000);
        
        OpenVehicles(fleetId);
        ClickIn(VehicleRow(plate), "a[href*='Maintenance']");
        Click(By.Id("btn-schedule"));
        ScheduleMaintenance("Діагностика ходової", 900);
        var maintenanceUrl = Driver.Url;
        WaitFor(By.Id("complete-card"));
        
        OpenVehicles(fleetId);
        ClickIn(VehicleRow(plate), ".btn-decommission");
        Assert.Equal("Авто списано.", SuccessText());
        Assert.Equal("0", Stat(fleetId, "stat-active"));
        
        Driver.Navigate().GoToUrl(maintenanceUrl);
        Click(By.CssSelector(".btn-complete"));
        WaitFor(By.CssSelector("#alert-success, #alert-error"));
        
        OpenVehicles(fleetId);
        var row = WaitFor(VehicleRow(plate));
        Assert.Single(row.FindElements(By.CssSelector(".btn-delete-vehicle")));
        Assert.Empty(row.FindElements(By.CssSelector(".btn-decommission")));
        Assert.Equal("0", Stat(fleetId, "stat-active"));
    }
}