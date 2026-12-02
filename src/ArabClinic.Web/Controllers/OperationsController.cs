using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace ArabClinic.Web.Controllers;
[Authorize(Roles = ClinicRoles.Admin)]
public sealed class OperationsController(ArabClinicDbContext db) : Controller
{
    public async Task<IActionResult> Contacts(CancellationToken ct) => View(await db.ContactSubmissions.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(ct));
    public async Task<IActionResult> Audit(CancellationToken ct) => View(await db.AuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct));
    public async Task<IActionResult> Departments(CancellationToken ct) => View(await db.Departments.AsNoTracking().Include(x => x.Specializations).OrderBy(x => x.Name).ToListAsync(ct));
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> SaveDepartment(int? id, string name, string? description, CancellationToken ct) { if (string.IsNullOrWhiteSpace(name)) return RedirectToAction(nameof(Departments)); var x = id.HasValue ? await db.Departments.FindAsync([id.Value], ct) : null; if (x is null) { x = new ArabClinic.Domain.Common.Department(); db.Departments.Add(x); } x.Name = name.Trim(); x.Description = description?.Trim(); await db.SaveChangesAsync(ct); return RedirectToAction(nameof(Departments)); }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> ContactStatus(int id, string status, CancellationToken ct) { var x = await db.ContactSubmissions.FindAsync([id], ct); if (x is null) return NotFound(); x.Status = status is "Resolved" ? "Resolved" : "InProgress"; await db.SaveChangesAsync(ct); return RedirectToAction(nameof(Contacts)); }
}