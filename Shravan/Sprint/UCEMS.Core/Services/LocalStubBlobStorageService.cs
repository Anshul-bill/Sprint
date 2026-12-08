using System.Text.Json;
using UCEMS.Core.DTOs;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Services;

/// <summary>
/// Local development storage that writes files under the app's <c>LocalBlobs</c> folder
/// instead of Azure Blob Storage.
/// </summary>
public class LocalStubBlobStorageService : IBlobStorageService
{
    private readonly string _basePath = Path.Combine(AppContext.BaseDirectory, "LocalBlobs");

    /// <inheritdoc/>
    public async Task<string> UploadEvidenceAsync(Guid submissionId, string fileName, Stream content, CancellationToken ct = default)
    {
        var dir = Path.Combine(_basePath, "evidence");
        Directory.CreateDirectory(dir);
        var safeName = $"{submissionId}_{Path.GetFileName(fileName)}";
        var fullPath = Path.Combine(dir, safeName);

        await using var fs = File.Create(fullPath);
        await content.CopyToAsync(fs, ct);

        return $"evidence/{safeName}";
    }

    /// <inheritdoc/>
    public async Task<string> UploadSubmissionJsonAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default)
    {
        var dir = Path.Combine(_basePath, "requests");
        Directory.CreateDirectory(dir);
        var fileName = $"{payload.SubmissionIdentifier}.json";
        var fullPath = Path.Combine(dir, fileName);

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(fullPath, json, ct);

        return $"requests/{fileName}";
    }
}