using FleetManager.Exceptions;
using FleetManager.Models;
using FleetManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace FleetManager.Controllers;

public class FleetsController(IFleetService service) : Controller
{
    public async Task<IActionResult> Index() => View(await service.GetAllAsync());

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var fleet = await service.GetByIdAsync(id);
            ViewBag.Stats = await service.GetStatisticsAsync(id);
            return View(fleet);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public IActionResult Create() => View(new Fleet { MaxVehicles = 10 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,City,MaxVehicles")] Fleet fleet)
    {
        if (!ModelState.IsValid) return View(fleet);
        try
        {
            await service.CreateAsync(fleet);
            TempData["Success"] = "Автопарк створено.";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(fleet);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            return View(await service.GetByIdAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,City,MaxVehicles")] Fleet fleet)
    {
        if (id != fleet.Id) return BadRequest();
        if (!ModelState.IsValid) return View(fleet);
        try
        {
            await service.UpdateAsync(fleet);
            TempData["Success"] = "Зміни збережено.";
            return RedirectToAction(nameof(Index));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(fleet);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await service.DeleteAsync(id);
            TempData["Success"] = "Автопарк видалено.";
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}