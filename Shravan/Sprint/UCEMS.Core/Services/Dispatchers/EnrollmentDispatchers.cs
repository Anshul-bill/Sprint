using UCEMS.Core.DTOs;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Services.Dispatchers;

// 1. Used locally when Blob:ServiceUri is NOT configured — immediately updates DB so you can test full flow!
public class LocalImmediateEnrollmentDispatcher : IEnrollmentDispatcher
{
    private readonly IBlobStorageService _blob;
    private readonly IEnrollmentReviewService _review;

    public LocalImmediateEnrollmentDispatcher(IBlobStorageService blob, IEnrollmentReviewService review)
    {
        _blob = blob;
        _review = review;
    }

    public async Task<ServiceResult<string>> DispatchAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default)
    {
        var jsonPath = await _blob.UploadSubmissionJsonAsync(payload, ct);
        var processed = await _review.ProcessSubmissionAsync(payload.SubmissionIdentifier, ct);
        return ServiceResult<string>.Ok(jsonPath, $"Submitted & processed locally: {processed.Data} ({processed.Message})");
    }
}

// 2. Used in Azure when Blob:ServiceUri IS configured — uploads JSON to Private Blob to trigger Event Grid!
public class AzureBlobEnrollmentDispatcher : IEnrollmentDispatcher
{
    private readonly IBlobStorageService _blob;

    public AzureBlobEnrollmentDispatcher(IBlobStorageService blob) => _blob = blob;

    public async Task<ServiceResult<string>> DispatchAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default)
    {
        var jsonPath = await _blob.UploadSubmissionJsonAsync(payload, ct);
        return ServiceResult<string>.Ok(jsonPath, "Queued in Azure Blob Storage for automated processing.");
    }
}