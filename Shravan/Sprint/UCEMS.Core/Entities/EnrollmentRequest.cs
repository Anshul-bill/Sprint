using System.ComponentModel.DataAnnotations;
using UCEMS.Core.Constants;

namespace UCEMS.Core.Entities;

public class EnrollmentRequest
{
    [Key]
    public int EnrollmentId { get; set; }

    public Guid SubmissionIdentifier { get; set; } = Guid.NewGuid();

    [Required]
    public string StudentId { get; set; } = string.Empty;
    public ApplicationUser Student { get; set; } = null!;

    public int BatchId { get; set; }
    public CourseBatch Batch { get; set; } = null!;

    [Required, MaxLength(30)]
    public string Status { get; set; } = EnrollmentStatus.Draft;

    [MaxLength(500)]
    public string? DecisionReason { get; set; }

    // Store private blob paths (NOT temporary SAS URLs)
    [MaxLength(500)]
    public string? JsonBlobUrl { get; set; }

    [MaxLength(500)]
    public string? EvidenceBlobUrl { get; set; }

    public DateTime? SubmittedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public string? ReviewedByAdminId { get; set; }
    public ApplicationUser? ReviewedByAdmin { get; set; }

    public ICollection<EnrollmentHistoryLog> HistoryLogs { get; set; } = new List<EnrollmentHistoryLog>();
    public ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}