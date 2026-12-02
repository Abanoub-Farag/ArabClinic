namespace ArabClinic.Application.Specializations;

public sealed record SpecializationDto(
    int SpecializationId,
    string Name,
    string? Description,
    int DoctorCount,
    int? DepartmentId = null,
    string? DepartmentName = null);

public interface ISpecializationService
{
    Task<IReadOnlyList<SpecializationDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SpecializationDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<(bool Success, string? Error, int Id)> CreateAsync(string name, string? description, int? departmentId = null, CancellationToken cancellationToken = default);
    Task<(bool Success, string? Error)> UpdateAsync(int id, string name, string? description, int? departmentId = null, CancellationToken cancellationToken = default);
    Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken cancellationToken = default);
}