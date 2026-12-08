namespace UCEMS.Core.DTOs;

/// <summary>
/// Request JSON uploaded to private Blob Storage and read by the Logic App and Azure Function.
/// Property names are part of the contract with the Logic App schema; do not rename them.
/// </summary>
public class EnrollmentSubmissionBlobDto
{
    /// <summary>
    /// Unique tracking id; also the blob file name and the idempotency key for processing.
    /// </summary>
    public Guid SubmissionIdentifier { get; set; }
    public int EnrollmentId { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public int BatchId { get; set; }
    public DateTime SubmittedAt { get; set; }

    /// <summary>
    /// Private storage path of the evidence file, or <c>null</c> if none was uploaded.
    /// </summary>
    public string? EvidenceBlobPath { get; set; }
}