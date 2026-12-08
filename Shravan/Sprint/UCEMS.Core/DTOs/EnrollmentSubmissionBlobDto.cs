namespace UCEMS.Core.DTOs;

// Exact JSON payload uploaded to private Blob Storage
public class EnrollmentSubmissionBlobDto
{
    public Guid SubmissionIdentifier { get; set; }
    public int EnrollmentId { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public int BatchId { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string? EvidenceBlobPath { get; set; }
}