using System.ComponentModel.DataAnnotations;

namespace UCEMS.Core.Entities;

public class EnrollmentHistoryLog
{
    [Key]
    public int HistoryId { get; set; }

    public int EnrollmentId { get; set; }
    public EnrollmentRequest Enrollment { get; set; } = null!;

    [MaxLength(30)]
    public string? PreviousStatus { get; set; }

    [Required, MaxLength(30)]
    public string NewStatus { get; set; } = string.Empty;

    public string? ChangedByUserId { get; set; }
    public ApplicationUser? ChangedByUser { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}