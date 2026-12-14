using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace FleetManagerUiTests;

public abstract class UiTestBase : IDisposable
{
    private const string PlateLetters = "АВЕІКМНОРСТХ";

    protected readonly IWebDriver Driver;
    protected readonly WebDriverWait Wait;
    protected readonly string BaseUrl;
    
    protected UiTestBase(AppFixture app)
    {
        BaseUrl = app.BaseUrl;

        var options = new EdgeOptions();
        if (Environment.GetEnvironmentVariable("HEADLESS") == "1")
            options.AddArgument("--headless=new");
        options.AddArgument("--start-maximized");
        options.AddArgument("--lang=en-US");
        options.AddArgument("--disable-smooth-scrolling");
        options.AddArgument("--force-prefers-reduced-motion");

        Driver = new EdgeDriver(options);
        Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(10))
        {
            PollingInterval = TimeSpan.FromMilliseconds(200)
        };
        Wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
    }

    public void Dispose() => Driver.Quit();
    

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    protected void Open(string path) => Driver.Navigate().GoToUrl(BaseUrl + path);

    protected IWebElement WaitFor(By by) =>
        Wait.Until(d => { var e = d.FindElement(by); return e.Displayed ? e : null; })!;
    
    private bool TryClick(Func<IWebElement> find)
    {
        var e = find();
        if (!e.Displayed || !e.Enabled) return false;

        ((IJavaScriptExecutor)Driver).ExecuteScript(
            "arguments[0].scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });", e);
        try
        {
            e.Click();
            return true;
        }
        catch (Exception ex) when (ex is ElementClickInterceptedException or ElementNotInteractableException)
        {
            return false;   
        }
    }

    protected void Click(By by) =>
        Wait.Until(d => TryClick(() => d.FindElement(by)));

    protected void ClickIn(By row, string css) =>
        Wait.Until(d => TryClick(() => d.FindElement(row).FindElement(By.CssSelector(css))));

    protected void ClickElement(Func<IWebElement> find) =>
        Wait.Until(_ => TryClick(find));

    protected void Type(By by, string text)
    {
        var e = WaitFor(by);
        e.Clear();
        e.SendKeys(text);
    }

    protected void Choose(By by, string visibleText) =>
        new SelectElement(WaitFor(by)).SelectByText(visibleText);
    
    protected void SetDate(By by, DateOnly date)
    {
        var el = WaitFor(by);
        ((IJavaScriptExecutor)Driver).ExecuteScript(
            "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
            el, date.ToString("yyyy-MM-dd"));
    }

    protected string SuccessText() => WaitFor(By.Id("alert-success")).Text.Trim();
    protected string ErrorText() => WaitFor(By.Id("alert-error")).Text.Trim();

    protected string ValidationSummary() =>
        Wait.Until(d => { var t = d.FindElement(By.Id("validation-summary")).Text.Trim(); return t.Length > 0 ? t : null; })!;

    protected string FieldError(string field) =>
        Wait.Until(d =>
        {
            var t = d.FindElement(By.CssSelector($"[data-valmsg-for='{field}']")).Text.Trim();
            return t.Length > 0 ? t : null;
        })!;
    
    protected static string UniqueName(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..(prefix.Length + 9)];

    protected static string NewLicense() => "LC" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    protected static string NewPlate()
    {
        string Letters() => new(Enumerable.Range(0, 2)
            .Select(_ => PlateLetters[Random.Shared.Next(PlateLetters.Length)]).ToArray());
        return $"{Letters()}{Random.Shared.Next(0, 10000):D4}{Letters()}";
    }
    
    protected static By FleetRow(string name) =>
        By.XPath($"//table[@id='fleets-table']//tr[td[normalize-space()='{name}']]");

    protected static By VehicleRow(string plate) =>
        By.XPath($"//table[@id='vehicles-table']//tr[td[contains(@class,'plate') and normalize-space()='{plate}']]");

    protected static By DriverRow(string name) =>
        By.XPath($"//table[@id='drivers-table']//tr[td[contains(@class,'driver-name') and normalize-space()='{name}']]");

    protected void OpenVehicles(int fleetId) => Open($"/Vehicles/Index?fleetId={fleetId}");
    protected void OpenDrivers(int fleetId) => Open($"/Drivers/Index?fleetId={fleetId}");

    protected string Stat(int fleetId, string statId)
    {
        Open($"/Fleets/Details/{fleetId}");
        return WaitFor(By.Id(statId)).Text.Trim();
    }
    
    protected int CreateFleet(string name, int capacity = 10, string city = "Київ")
    {
        Open("/Fleets/Create");
        Type(By.Id("Name"), name);
        Type(By.Id("City"), city);
        Type(By.Id("MaxVehicles"), capacity.ToString());
        Click(By.Id("btn-save"));
        Assert.Equal("Автопарк створено.", SuccessText());

        ClickIn(FleetRow(name), "a.btn-outline-primary"); 
        Wait.Until(d => d.Url.Contains("/Fleets/Details/"));
        return int.Parse(Driver.Url.TrimEnd('/').Split('/').Last().Split('?')[0]);
    }

    protected void FillVehicleForm(string brand, string model, string plate, int year,
        string category, int mileage, int lastService)
    {
        Type(By.Id("Brand"), brand);
        Type(By.Id("Model"), model);
        Type(By.Id("PlateNumber"), plate);
        Type(By.Id("Year"), year.ToString());
        Choose(By.Id("Category"), category);
        Type(By.Id("Mileage"), mileage.ToString());
        Type(By.Id("LastServiceMileage"), lastService.ToString());
    }

    protected void AddVehicle(int fleetId, string plate, string category = "B", int mileage = 0, int lastService = 0)
    {
        Open($"/Vehicles/Create?fleetId={fleetId}");
        FillVehicleForm("Toyota", "Camry", plate, 2020, category, mileage, lastService);
        Click(By.Id("btn-save"));
        Assert.Equal("Авто додано.", SuccessText());
    }

    protected void SetMileage(string plate, int value)
    {
        var row = VehicleRow(plate);
        var input = Wait.Until(d => d.FindElement(row).FindElement(By.CssSelector(".mileage-input")))!;
        input.Clear();
        input.SendKeys(value.ToString());
        ClickIn(row, ".btn-update-mileage");
    }

    protected void FillDriverForm(string name, string license, string category, DateOnly expiry)
    {
        Type(By.Id("FullName"), name);
        Type(By.Id("LicenseNumber"), license);
        Choose(By.Id("LicenseCategory"), category);
        SetDate(By.Id("LicenseExpiry"), expiry);
    }

    protected void AddDriver(int fleetId, string name, string category, DateOnly expiry)
    {
        Open($"/Drivers/Create?fleetId={fleetId}");
        FillDriverForm(name, NewLicense(), category, expiry);
        Click(By.Id("btn-save"));
        Assert.Equal("Водія додано.", SuccessText());
    }

    protected void AssignDriver(string driverName, string optionText)
    {
        var row = DriverRow(driverName);
        var select = Wait.Until(d => d.FindElement(row).FindElement(By.CssSelector(".select-vehicle")))!;
        new SelectElement(select).SelectByText(optionText);
        ClickIn(row, ".btn-assign");
    }
    
    protected void ScheduleMaintenance(string description, int cost)
    {
        Wait.Until(d => d.Url.Contains("/Maintenance/Schedule"));
        Type(By.Id("Description"), description);
        Type(By.Id("Cost"), cost.ToString());
        Click(By.Id("btn-save"));
        Assert.Contains("ТО заплановано", SuccessText());
    }
}