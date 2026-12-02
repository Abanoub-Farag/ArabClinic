using System.Globalization;

using ArabClinic.Domain.Common;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Web.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class OperationsController(ArabClinicDbContext db) : Controller
{
    public async Task<IActionResult> Contacts(string? status, string? search, CancellationToken cancellationToken)
    {
        var query = db.ContactSubmissions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(item => item.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Name.Contains(term) || item.Email.Contains(term) ||
                item.Subject.Contains(term) || item.Message.Contains(term));
        }

        ViewData["Status"] = status;
        ViewData["Search"] = search;
        return View(await query.OrderByDescending(item => item.CreatedAt).ToListAsync(cancellationToken));
    }

    public async Task<IActionResult> Audit(
        string? search, string? action, string? entity, DateTime? from, DateTime? to,
        CancellationToken cancellationToken)
    {
        var query = db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => (item.Details != null && item.Details.Contains(term)) ||
                (item.EntityId != null && item.EntityId.Contains(term)) ||
                (item.UserId != null && item.UserId.Contains(term)));
        }
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(item => item.Action == action);
        if (!string.IsNullOrWhiteSpace(entity)) query = query.Where(item => item.EntityType == entity);
        if (from.HasValue) query = query.Where(item => item.CreatedAt >= from.Value.Date);
        if (to.HasValue) query = query.Where(item => item.CreatedAt < to.Value.Date.AddDays(1));

        var logs = await query.OrderByDescending(item => item.CreatedAt).Take(500).ToListAsync(cancellationToken);
        var userIds = logs.Where(item => item.UserId != null).Select(item => item.UserId!).Distinct().ToArray();
        ViewBag.UserNames = await db.Users.AsNoTracking().Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName, cancellationToken);
        ViewBag.Actions = await db.AuditLogs.AsNoTracking().Select(item => item.Action).Distinct().OrderBy(value => value).ToListAsync(cancellationToken);
        ViewBag.Entities = await db.AuditLogs.AsNoTracking().Select(item => item.EntityType).Distinct().OrderBy(value => value).ToListAsync(cancellationToken);
        ViewData["Search"] = search;
        ViewData["Action"] = action;
        ViewData["Entity"] = entity;
        ViewData["From"] = from?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ViewData["To"] = to?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return View(logs);
    }

    public async Task<IActionResult> Departments(string? search, CancellationToken cancellationToken)
    {
        var query = db.Departments.AsNoTracking().Include(item => item.Specializations).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Name.Contains(term) ||
                (item.Description != null && item.Description.Contains(term)));
        }
        ViewData["Search"] = search;
        return View(await query.OrderBy(item => item.Name).ToListAsync(cancellationToken));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDepartment(int? id, string name, string? description, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["DepartmentError"] = "Department name is required.";
            return RedirectToAction(nameof(Departments));
        }

        var duplicate = await db.Departments.AnyAsync(item => item.Name == name.Trim() && item.DepartmentId != id, cancellationToken);
        if (duplicate)
        {
            TempData["DepartmentError"] = "A department with this name already exists.";
            return RedirectToAction(nameof(Departments));
        }

        var department = id.HasValue ? await db.Departments.FindAsync([id.Value], cancellationToken) : null;
        if (id.HasValue && department is null) return NotFound();
        if (department is null)
        {
            department = new Department();
            db.Departments.Add(department);
        }
        department.Name = name.Trim();
        department.Description = description?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        TempData["DepartmentMessage"] = id.HasValue ? "Department updated." : "Department created.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ContactStatus(int id, string status, CancellationToken cancellationToken)
    {
        var submission = await db.ContactSubmissions.FindAsync([id], cancellationToken);
        if (submission is null) return NotFound();
        submission.Status = status is "Resolved" ? "Resolved" : "InProgress";
        await db.SaveChangesAsync(cancellationToken);
        TempData["ContactMessage"] = "Contact request status updated.";
        return RedirectToAction(nameof(Contacts));
    }
}