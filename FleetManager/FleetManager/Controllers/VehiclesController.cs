using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetManager.Controllers;

public class VehiclesController(IVehicleService vehicles, IFleetService fleets) : Controller
{
    public async Task<IActionResult> Index(int fleetId)
    {
        try
        {
            ViewBag.Fleet = await fleets.GetByIdAsync(fleetId);
            return View(await vehicles.GetByFleetAsync(fleetId));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public async Task<IActionResult> ServiceDue(int fleetId)
    {
        try
        {
            ViewBag.Fleet = await fleets.GetByIdAsync(fleetId);
            return View(await vehicles.GetServiceDueAsync(fleetId));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public async Task<IActionResult> Create(int fleetId)
    {
        await FillFleetsAsync(fleetId);
        return View(new Vehicle { FleetId = fleetId, Year = DateTime.Now.Year });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FleetId,Brand,Model,PlateNumber,Year,Category,Mileage,LastServiceMileage")] Vehicle vehicle)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await vehicles.CreateAsync(vehicle);
                TempData["Success"] = "Авто додано.";
                return RedirectToAction(nameof(Index), new { fleetId = vehicle.FleetId });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (NotFoundException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }
        await FillFleetsAsync(vehicle.FleetId);
        return View(vehicle);
    }

    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            return View(await vehicles.GetByIdAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FleetId,Brand,Model,PlateNumber,Year")] Vehicle vehicle)
    {
        if (id != vehicle.Id) return BadRequest();
        ModelState.Remove(nameof(Vehicle.Category));
        if (!ModelState.IsValid) return View(vehicle);
        try
        {
            await vehicles.UpdateAsync(vehicle);
            TempData["Success"] = "Зміни збережено.";
            return RedirectToAction(nameof(Index), new { fleetId = vehicle.FleetId });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(vehicle);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateMileage(int id, int fleetId, int mileage) =>
        RunAsync(() => vehicles.UpdateMileageAsync(id, mileage), "Пробіг оновлено.", fleetId);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Decommission(int id, int fleetId) =>
        RunAsync(() => vehicles.DecommissionAsync(id), "Авто списано.", fleetId);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(int id, int fleetId) =>
        RunAsync(() => vehicles.DeleteAsync(id), "Авто видалено.", fleetId);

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

    private async Task FillFleetsAsync(int selectedId) =>
        ViewBag.Fleets = new SelectList(await fleets.GetAllAsync(), "Id", "Name", selectedId);
}