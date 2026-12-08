using UCEMS.Core.DTOs;

namespace UCEMS.Core.Services.Interfaces;

// Abstracts what happens AFTER a student submits an enrollment:
// - Local Dev: uploads to LocalBlobs AND immediately runs EnrollmentReviewService so SQL updates!
// - Azure Prod: uploads to Private Azure Blob (Event Grid -> Logic App -> Function takes over!)
public interface IEnrollmentDispatcher
{
    Task<ServiceResult<string>> DispatchAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default);
}