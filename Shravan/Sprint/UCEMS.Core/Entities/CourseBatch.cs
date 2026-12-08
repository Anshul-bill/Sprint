using System.ComponentModel.DataAnnotations;

namespace UCEMS.Core.Entities;

public class CourseBatch
{
    [Key]
    public int BatchId { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int TermId { get; set; }
    public AcademicTerm Term { get; set; } = null!;

    [Required, MaxLength(50)]
    public string BatchCode { get; set; } = string.Empty; // e.g., B-01

    [Required, MaxLength(150)]
    public string InstructorName { get; set; } = string.Empty;

    public int MaxCapacity { get; set; }
    public int EnrolledCount { get; set; } = 0;
    public bool RequiresManualApproval { get; set; } = false;

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<BatchSchedule> Schedules { get; set; } = new List<BatchSchedule>();
    public ICollection<EnrollmentRequest> EnrollmentRequests { get; set; } = new List<EnrollmentRequest>();
}