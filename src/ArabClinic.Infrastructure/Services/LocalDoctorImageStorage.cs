using ArabClinic.Application.Doctors;

using Microsoft.AspNetCore.Hosting;

namespace ArabClinic.Infrastructure.Services;

public sealed class LocalDoctorImageStorage(IWebHostEnvironment environment) : IDoctorImageStorage
{
    private const string PublicFolder = "uploads/doctors";

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        var normalizedExtension = extension.ToLowerInvariant();
        if (normalizedExtension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new ArgumentException("Doctor photos must be JPG, PNG, or WebP files.", nameof(extension));

        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var folder = Path.Combine(root, "uploads", "doctors");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{normalizedExtension}";
        var absolutePath = Path.Combine(folder, fileName);
        await using var output = new FileStream(absolutePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await content.CopyToAsync(output, cancellationToken);
        return $"/{PublicFolder}/{fileName}";
    }

    public Task DeleteAsync(string? imagePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !imagePath.StartsWith($"/{PublicFolder}/", StringComparison.Ordinal))
            return Task.CompletedTask;

        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var fileName = Path.GetFileName(imagePath);
        var absolutePath = Path.Combine(root, "uploads", "doctors", fileName);
        if (File.Exists(absolutePath)) File.Delete(absolutePath);
        return Task.CompletedTask;
    }
}