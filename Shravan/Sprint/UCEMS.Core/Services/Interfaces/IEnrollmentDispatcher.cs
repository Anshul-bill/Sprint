using UCEMS.Core.DTOs;

namespace UCEMS.Core.Services.Interfaces;

/// <summary>
/// Decides what happens after a student submits an enrollment request.
/// Locally, the request is processed immediately; in Azure, the JSON is uploaded to private Blob Storage
/// and Event Grid, the Logic App and the Function take over.
/// </summary>
public interface IEnrollmentDispatcher
{
    /// <summary>
    /// Publishes a submitted request for processing.
    /// </summary>
    /// <param name="payload">Request data written as JSON.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The JSON storage path in <see cref="ServiceResult{T}.Data"/> and a user-facing message.</returns>
    Task<ServiceResult<string>> DispatchAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default);
}
