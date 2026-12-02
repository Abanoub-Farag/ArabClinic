using ArabClinic.Application.Specializations;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Web.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class SpecializationsController(ISpecializationService service, ArabClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var items = await service.GetAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(item => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (item.DepartmentName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)).ToArray();
        }
        ViewData["Search"] = search;
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new SpecializationAdminViewModel();
        await PopulateDepartments(model, cancellationToken);
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecializationAdminViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { await PopulateDepartments(model, cancellationToken); return View("Edit", model); }
        var result = await service.CreateAsync(model.Name, model.Description, model.DepartmentId, cancellationToken);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Unable to create specialization.");
            await PopulateDepartments(model, cancellationToken);
            return View("Edit", model);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var item = await service.GetByIdAsync(id, cancellationToken);
        if (item is null) return NotFound();
        var model = new SpecializationAdminViewModel
        {
            SpecializationId = item.SpecializationId,
            Name = item.Name,
            Description = item.Description,
            DepartmentId = item.DepartmentId
        };
        await PopulateDepartments(model, cancellationToken);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SpecializationAdminViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { await PopulateDepartments(model, cancellationToken); return View(model); }
        var result = await service.UpdateAsync(model.SpecializationId, model.Name, model.Description, model.DepartmentId, cancellationToken);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Unable to update specialization.");
            await PopulateDepartments(model, cancellationToken);
            return View(model);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await service.DeleteAsync(id, cancellationToken);
        TempData[result.Success ? "SpecializationSuccess" : "SpecializationError"] =
            result.Success ? "Specialization deleted." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDepartments(SpecializationAdminViewModel model, CancellationToken cancellationToken)
    {
        model.Departments = await db.Departments.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name)
            .Select(item => new SelectListItem(item.Name, item.DepartmentId.ToString(System.Globalization.CultureInfo.InvariantCulture), item.DepartmentId == model.DepartmentId))
            .ToListAsync(cancellationToken);
    }
}