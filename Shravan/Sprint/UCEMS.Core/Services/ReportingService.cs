using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Constants;
using UCEMS.Core.Data;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Services;

/// <inheritdoc cref="IReportingService"/>
public class ReportingService : IReportingService
{
    private readonly ApplicationDbContext _db;
    public ReportingService(ApplicationDbContext db) => _db = db;

    /// <inheritdoc/>
    public async Task<List<BatchCapacityReportItem>> GetCapacityReportAsync(int? termId = null, CancellationToken ct = default)
    {
        var query = _db.CourseBatches.AsNoTracking();
        if (termId.HasValue) query = query.Where(b => b.TermId == termId.Value);

        return await query
            .Select(b => new BatchCapacityReportItem
            {
                TermName = b.Term.TermName,
                CourseCode = b.Course.CourseCode,
                CourseTitle = b.Course.CourseTitle,
                BatchCode = b.BatchCode,
                MaxCapacity = b.MaxCapacity,
                ConfirmedCount = b.EnrolledCount,
                PendingCount = b.EnrollmentRequests.Count(r =>
                    r.Status == EnrollmentStatus.Submitted || r.Status == EnrollmentStatus.PendingReview)
            })
            .OrderBy(r => r.TermName).ThenBy(r => r.CourseCode).ThenBy(r => r.BatchCode)
            .ToListAsync(ct);
    }
}