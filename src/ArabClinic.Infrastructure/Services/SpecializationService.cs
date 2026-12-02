using ArabClinic.Application.Specializations;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Services;

public sealed class SpecializationService(ArabClinicDbContext dbContext) : ISpecializationService
{
    public async Task<IReadOnlyList<SpecializationDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var specializations = await dbContext.Specializations
            .AsNoTracking()
            .Include(s => s.Doctors)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return specializations
            .Select(s => new SpecializationDto(s.SpecializationId, s.Name, s.Description, s.Doctors.Count(d => d.IsApproved)))
            .ToList();
    }

    public async Task<SpecializationDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var spec = await dbContext.Specializations
            .AsNoTracking()
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.SpecializationId == id, cancellationToken);

        return spec == null
            ? null
            : new SpecializationDto(spec.SpecializationId, spec.Name, spec.Description, spec.Doctors.Count(d => d.IsApproved));
    }

    public async Task<(bool Success, string? Error, int Id)> CreateAsync(
        string name, string? description, CancellationToken cancellationToken = default)
    {
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) return (false, "Enter a valid name.", 0);
        if (await dbContext.Specializations.AnyAsync(item => item.Name == name, cancellationToken))
            return (false, "A specialization with this name already exists.", 0);
        var entity = new Domain.Specializations.Specialization
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
        };
        dbContext.Specializations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, null, entity.SpecializationId);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(
        int id, string name, string? description, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Specializations.FindAsync([id], cancellationToken);
        if (entity is null) return (false, "Specialization not found.");
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) return (false, "Enter a valid name.");
        if (await dbContext.Specializations.AnyAsync(item => item.SpecializationId != id && item.Name == name, cancellationToken))
            return (false, "A specialization with this name already exists.");
        entity.Name = name;
        entity.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Specializations.Include(item => item.Doctors)
            .FirstOrDefaultAsync(item => item.SpecializationId == id, cancellationToken);
        if (entity is null) return (false, "Specialization not found.");
        if (entity.Doctors.Count > 0) return (false, "Reassign doctors before deleting this specialization.");
        dbContext.Specializations.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (true, null);
    }
}