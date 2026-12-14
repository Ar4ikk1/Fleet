using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace FleetManager.Controllers;

public class MaintenanceController(IMaintenanceService maintenance, IVehicleService vehicles) : Controller
{
    public async Task<IActionResult> Index(int vehicleId)
    {
        try
        {
            ViewBag.Vehicle = await vehicles.GetByIdAsync(vehicleId);
            return View(await maintenance.GetByVehicleAsync(vehicleId));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public IActionResult Schedule(int vehicleId) =>
        View(new MaintenanceRecord { VehicleId = vehicleId, ScheduledDate = DateOnly.FromDateTime(DateTime.Today) });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(
        [Bind("VehicleId,ScheduledDate,Description,Cost")] MaintenanceRecord record)
    {
        if (!ModelState.IsValid) return View(record);
        try
        {
            await maintenance.ScheduleAsync(record);
            TempData["Success"] = "ТО заплановано, авто переведено в статус «На обслуговуванні».";
            return RedirectToAction(nameof(Index), new { vehicleId = record.VehicleId });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(record);
        }
        catch (NotFoundException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(record);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, int vehicleId, decimal cost)
    {
        try
        {
            await maintenance.CompleteAsync(id, cost);
            TempData["Success"] = "ТО завершено.";
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { vehicleId });
    }
}