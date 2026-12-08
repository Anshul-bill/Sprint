using System.ComponentModel.DataAnnotations;

namespace UCEMS.Core.Entities;

public class NotificationLog
{
    [Key]
    public int NotificationId { get; set; }

    public int EnrollmentId { get; set; }
    public EnrollmentRequest Enrollment { get; set; } = null!;

    [Required, MaxLength(256)]
    public string RecipientEmail { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string DeliveryStatus { get; set; } = string.Empty;

    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}