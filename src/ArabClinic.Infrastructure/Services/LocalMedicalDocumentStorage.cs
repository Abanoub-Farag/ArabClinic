using ArabClinic.Application.MedicalRecords;

using Microsoft.Extensions.Configuration;

namespace ArabClinic.Infrastructure.Services;

public sealed class LocalMedicalDocumentStorage : IMedicalDocumentStorage
{
    private readonly string _root;

    public LocalMedicalDocumentStorage(IConfiguration configuration)
    {
        _root = configuration["MedicalDocuments:Path"]
            ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "medical-documents");
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        extension = extension.ToLowerInvariant();
        var storageKey = $"{Guid.NewGuid():N}{extension}";
        var path = Resolve(storageKey);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await content.CopyToAsync(output, cancellationToken);
        return storageKey;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var path = Resolve(storageKey);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var path = Resolve(storageKey);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string Resolve(string storageKey)
    {
        var safeName = Path.GetFileName(storageKey);
        if (!string.Equals(storageKey, safeName, StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid document key.");
        return Path.Combine(_root, safeName);
    }
}