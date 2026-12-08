using UCEMS.Core.DTOs;
using UCEMS.Core.Entities;

namespace UCEMS.Core.Services.Interfaces;

public interface ICourseCatalogService
{
    Task<List<CourseBatch>> GetActiveCatalogAsync(string? search, bool onlyAvailable, CancellationToken ct = default);
    Task<List<Course>> GetAllCoursesAsync(CancellationToken ct = default);
    Task<List<AcademicTerm>> GetAllTermsAsync(CancellationToken ct = default);
    Task<CourseBatch?> GetBatchWithDetailsAsync(int batchId, CancellationToken ct = default);
    Task<ServiceResult<int>> CreateCourseAsync(Course course, List<int>? prerequisiteIds, CancellationToken ct = default);
    Task<ServiceResult> UpdateCourseAsync(Course course, List<int>? prerequisiteIds, CancellationToken ct = default);
    Task<ServiceResult> DeactivateCourseAsync(int courseId, CancellationToken ct = default);
    Task<ServiceResult<int>> CreateBatchAsync(CourseBatch batch, List<BatchSchedule> schedules, CancellationToken ct = default);
}

public interface IEnrollmentEligibilityService
{
    Task<ServiceResult> ValidateEligibilityAsync(string studentId, int batchId, int? ignoreEnrollmentId = null, CancellationToken ct = default);
}

public interface IBlobStorageService
{
    Task<string> UploadEvidenceAsync(Guid submissionId, string fileName, Stream content, CancellationToken ct = default);
    Task<string> UploadSubmissionJsonAsync(EnrollmentSubmissionBlobDto payload, CancellationToken ct = default);
}

public interface IEnrollmentService
{
    Task<List<EnrollmentRequest>> GetStudentEnrollmentsAsync(string studentId, CancellationToken ct = default);
    Task<ServiceResult<int>> CreateDraftAsync(string studentId, int batchId, CancellationToken ct = default);
    Task<ServiceResult> UpdateDraftAsync(string studentId, int enrollmentId, int newBatchId, CancellationToken ct = default);
    Task<ServiceResult> DeleteDraftAsync(string studentId, int enrollmentId, CancellationToken ct = default);
    Task<ServiceResult<Guid>> SubmitDraftAsync(string studentId, int enrollmentId, Stream? evidenceStream, string? evidenceFileName, CancellationToken ct = default);
    Task<ServiceResult> WithdrawAsync(string studentId, int enrollmentId, CancellationToken ct = default);
}

public interface IEnrollmentReviewService
{
    Task<List<EnrollmentRequest>> GetPendingReviewsAsync(CancellationToken ct = default);
    // Called by Azure Function (automated pipeline) AND local smoke test
    Task<ServiceResult<string>> ProcessSubmissionAsync(Guid submissionIdentifier, CancellationToken ct = default);
    // Called by Academic Admin in EnrollmentReviewController
    Task<ServiceResult> AdminDecideAsync(int enrollmentId, string adminUserId, bool approve, string? reason, CancellationToken ct = default);
}

public interface IReportingService
{
    Task<List<BatchCapacityReportItem>> GetCapacityReportAsync(int? termId = null, CancellationToken ct = default);
}

public class BatchCapacityReportItem
{
    public string TermName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string BatchCode { get; set; } = string.Empty;
    public int MaxCapacity { get; set; }
    public int ConfirmedCount { get; set; }
    public int PendingCount { get; set; }
    public int AvailableSeats => Math.Max(0, MaxCapacity - ConfirmedCount);
    public double UtilizationPercent => MaxCapacity == 0 ? 0 : Math.Round((double)ConfirmedCount / MaxCapacity * 100, 1);
}