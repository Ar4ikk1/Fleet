using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace FleetManager.Controllers;

public class DriversController(IDriverService drivers, IVehicleService vehicles, IFleetService fleets) : Controller
{
    public async Task<IActionResult> Index(int fleetId)
    {
        try
        {
            ViewBag.Fleet = await fleets.GetByIdAsync(fleetId);
            ViewBag.Vehicles = await vehicles.GetByFleetAsync(fleetId);
            return View(await drivers.GetByFleetAsync(fleetId));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public async Task<IActionResult> ExpiringLicenses(int fleetId)
    {
        try
        {
            ViewBag.Fleet = await fleets.GetByIdAsync(fleetId);
            return View(await drivers.GetExpiringLicensesAsync(fleetId));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public IActionResult Create(int fleetId) =>
        View(new Driver { FleetId = fleetId, LicenseExpiry = DateOnly.FromDateTime(DateTime.Today.AddYears(1)) });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FleetId,FullName,LicenseNumber,LicenseCategory,LicenseExpiry")] Driver driver)
    {
        if (!ModelState.IsValid) return View(driver);
        try
        {
            await drivers.CreateAsync(driver);
            TempData["Success"] = "Водія додано.";
            return RedirectToAction(nameof(Index), new { fleetId = driver.FleetId });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(driver);
        }
        catch (NotFoundException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(driver);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            return View(await drivers.GetByIdAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,FleetId,FullName,LicenseNumber,LicenseCategory,LicenseExpiry")] Driver driver)
    {
        if (id != driver.Id) return BadRequest();
        if (!ModelState.IsValid) return View(driver);
        try
        {
            await drivers.UpdateAsync(driver);
            TempData["Success"] = "Дані водія оновлено.";
            return RedirectToAction(nameof(Index), new { fleetId = driver.FleetId });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(driver);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Assign(int driverId, int vehicleId, int fleetId) =>
        RunAsync(() => drivers.AssignAsync(driverId, vehicleId), "Водія закріплено за авто.", fleetId);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Unassign(int driverId, int fleetId) =>
        RunAsync(() => drivers.UnassignAsync(driverId), "Водія відкріплено.", fleetId);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(int id, int fleetId) =>
        RunAsync(() => drivers.DeleteAsync(id), "Водія видалено.", fleetId);

    private async Task<IActionResult> RunAsync(Func<Task> action, string success, int fleetId)
    {
        try
        {
            await action();
            TempData["Success"] = success;
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { fleetId });
    }
}