using System.ComponentModel.DataAnnotations;
using UCEMS.Core.Entities;

namespace UCEMS.Web.ViewModels;

public class StudentDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string? RollNumber { get; set; }
    public AcademicTerm? ActiveTerm { get; set; }
    public int ConfirmedCount { get; set; }
    public int ProcessingOrPendingCount { get; set; }
    public int DraftCount { get; set; }
    public List<EnrollmentRequest> RecentRequests { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public AcademicTerm? ActiveTerm { get; set; }
    public int ActiveBatchesCount { get; set; }
    public int PendingReviewsCount { get; set; }
    public int ConfirmedSeatsCount { get; set; }
    public int TotalCapacity { get; set; }
    public double OverallFillPercent => TotalCapacity == 0 ? 0 : Math.Round((double)ConfirmedSeatsCount / TotalCapacity * 100, 1);
}

public class CourseBatchUpsertViewModel
{
    public int? CourseId { get; set; }
    [Required, MaxLength(20)] public string CourseCode { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string CourseTitle { get; set; } = string.Empty;
    [Range(1, 10)] public int Credits { get; set; } = 3;
    public int? PrerequisiteCourseId { get; set; }

    // Initial Batch details
    [Required] public int TermId { get; set; }
    [Required, MaxLength(50)] public string BatchCode { get; set; } = "B-01";
    [Required, MaxLength(150)] public string InstructorName { get; set; } = string.Empty;
    [Range(1, 500)] public int MaxCapacity { get; set; } = 40;
    public bool RequiresManualApproval { get; set; } = false;

    // Schedule slot
    [Range(0, 6)] public int DayOfWeek { get; set; } = 1;
    public TimeSpan StartTime { get; set; } = new(10, 0, 0);
    public TimeSpan EndTime { get; set; } = new(11, 30, 0);
    [MaxLength(50)] public string? RoomNumber { get; set; } = "Room 101";
}