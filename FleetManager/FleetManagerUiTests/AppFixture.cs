using System.Diagnostics;

namespace FleetManagerUiTests;

public sealed class AppFixture : IDisposable
{
    private readonly Process? _process;
    private readonly string? _dbDir;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(2) };

    public string BaseUrl { get; }

    public AppFixture()
    {
        var external = Environment.GetEnvironmentVariable("BASE_URL");
        if (!string.IsNullOrWhiteSpace(external))
        {
            BaseUrl = external.TrimEnd('/');
            return;
        }

        BaseUrl = "http://127.0.0.1:5099";
        var project = FindProject();
        _dbDir = Path.Combine(Path.GetTempPath(), "fleet-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dbDir);

        var psi = new ProcessStartInfo("dotnet",
            $"run --project \"{project}\" --no-launch-profile --urls {BaseUrl}")
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(project)!
        };
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        psi.Environment["ConnectionStrings__Default"] =
            $"Data Source={Path.Combine(_dbDir, "ui-tests.db")}";

        _process = Process.Start(psi)!;

        if (!SpinWait.SpinUntil(IsUp, TimeSpan.FromSeconds(120)))
            throw new TimeoutException("Застосунок не став доступним за 120 с.");
    }

    private bool IsUp()
    {
        if (_process!.HasExited)
            throw new InvalidOperationException("Застосунок завершився під час запуску — перевірте, чи збирається проєкт.");
        try { return _http.GetAsync(BaseUrl).GetAwaiter().GetResult().IsSuccessStatusCode; }
        catch { return false; }
    }

    private static string FindProject()
    {
        var env = Environment.GetEnvironmentVariable("APP_PROJECT");
        if (!string.IsNullOrWhiteSpace(env)) return env;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "FleetManager", "FleetManager.csproj");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Не знайдено FleetManager/FleetManager.csproj. Задайте APP_PROJECT.");
    }

    public void Dispose()
    {
        try { _process?.Kill(entireProcessTree: true); } catch {}
        _http.Dispose();
        try { if (_dbDir is not null) Directory.Delete(_dbDir, true); } catch {}
    }
}