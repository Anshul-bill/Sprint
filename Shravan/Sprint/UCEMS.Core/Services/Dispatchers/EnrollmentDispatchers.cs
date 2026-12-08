using UCEMS.Core.DTOs;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Services.Dispatchers;

/// <summary>
/// Local development dispatcher, used when <c>Blob:ServiceUri</c> is not configured.
/// Saves the JSON locally and processes the request immediately, so the full flow works without Azure.
/// </summary>
public class LocalImmediateEnrollmentDispatcher : IEnrollmentDispatcher
{
    private readonly IBlobStorageService _blob;
    private readonly IEnrollmentReviewService _review;

    public LocalImmediateEnrollmentDispatcher(IBlobStorageService blob, IEnrollmentReviewService review)
    {
        _blob = blob;
        _review = review;
    }

    /// <inheritdoc/>
    public async Task<ServiceResult<string>> DispatchAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default)
    {
        var jsonPath = await _blob.UploadSubmissionJsonAsync(payload, ct);
        var processed = await _review.ProcessSubmissionAsync(payload.SubmissionIdentifier, ct);
        return ServiceResult<string>.Ok(jsonPath, $"Submitted & processed locally: {processed.Data} ({processed.Message})");
    }
}

/// <summary>
/// Azure dispatcher, used when <c>Blob:ServiceUri</c> is configured. Only uploads the JSON;
/// Event Grid, the Logic App and the Function process it asynchronously.
/// </summary>
public class AzureBlobEnrollmentDispatcher : IEnrollmentDispatcher
{
    private readonly IBlobStorageService _blob;

    public AzureBlobEnrollmentDispatcher(IBlobStorageService blob) => _blob = blob;

    /// <inheritdoc/>
    public async Task<ServiceResult<string>> DispatchAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default)
    {
        var jsonPath = await _blob.UploadSubmissionJsonAsync(payload, ct);
        return ServiceResult<string>.Ok(jsonPath, "Queued in Azure Blob Storage for automated processing.");
    }
}