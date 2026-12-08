using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Constants;
using UCEMS.Core.Data;
using UCEMS.Core.DTOs;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Services;

/// <inheritdoc cref="IEnrollmentEligibilityService"/>
public class EnrollmentEligibilityService : IEnrollmentEligibilityService
{
    private readonly ApplicationDbContext _db;

    public EnrollmentEligibilityService(ApplicationDbContext db) => _db = db;

    /// <inheritdoc/>
    public async Task<ServiceResult> ValidateEligibilityAsync(
        string studentId, int batchId, int? ignoreEnrollmentId = null, CancellationToken ct = default)
    {
        var nowUtc = DateTime.UtcNow;

        // 1. Active student check
        var student = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == studentId, ct);
        if (student is null || !student.IsActive)
            return ServiceResult.Fail("Student account is inactive or not found.");

        // 2. Load batch + course + term + schedules + prerequisites
        var batch = await _db.CourseBatches
            .AsNoTracking()
            .Include(b => b.Course).ThenInclude(c => c.Prerequisites).ThenInclude(p => p.RequiredCourse)
            .Include(b => b.Term)
            .Include(b => b.Schedules)
            .FirstOrDefaultAsync(b => b.BatchId == batchId, ct);

        if (batch is null || !batch.Course.IsActive || !batch.Term.IsActive)
            return ServiceResult.Fail("Selected course or term is not active.");

        // 3. Registration window check (UTC)
        if (nowUtc < batch.Term.RegistrationStartDate || nowUtc > batch.Term.RegistrationEndDate)
            return ServiceResult.Fail($"Registration for {batch.Term.TermName} is closed.");

        // 4. Prerequisite check
        var requiredCourseIds = batch.Course.Prerequisites.Select(p => p.RequiredCourseId).ToList();
        if (requiredCourseIds.Count > 0)
        {
            var completedIds = await _db.StudentCompletedCourses
                .AsNoTracking()
                .Where(sc => sc.StudentId == studentId && requiredCourseIds.Contains(sc.CourseId))
                .Select(sc => sc.CourseId)
                .ToListAsync(ct);

            var missing = batch.Course.Prerequisites
                .Where(p => !completedIds.Contains(p.RequiredCourseId))
                .Select(p => p.RequiredCourse.CourseCode)
                .ToList();

            if (missing.Count > 0)
                return ServiceResult.Fail($"Eligibility check failed: Missing prerequisite(s): {string.Join(", ", missing)}.");
        }

        // 5. Duplicate active enrollment check (same student + same batch)
        var activeStatuses = new[] { EnrollmentStatus.Submitted, EnrollmentStatus.PendingReview, EnrollmentStatus.Confirmed };
        var hasDuplicate = await _db.EnrollmentRequests
            .AsNoTracking()
            .AnyAsync(r => r.StudentId == studentId
                        && r.BatchId == batchId
                        && activeStatuses.Contains(r.Status)
                        && (!ignoreEnrollmentId.HasValue || r.EnrollmentId != ignoreEnrollmentId.Value), ct);

        if (hasDuplicate)
            return ServiceResult.Fail($"You already have an active or confirmed enrollment for {batch.Course.CourseCode}.");

        // 6. Overlapping confirmed class schedules in the same term
        var confirmedSchedules = await (
                from r in _db.EnrollmentRequests.AsNoTracking()
                where r.StudentId == studentId
                   && r.Status == EnrollmentStatus.Confirmed
                   && r.Batch.TermId == batch.TermId
                   && (!ignoreEnrollmentId.HasValue || r.EnrollmentId != ignoreEnrollmentId.Value)
                join s in _db.BatchSchedules on r.BatchId equals s.BatchId
                select new { r.Batch.Course.CourseCode, s.DayOfWeek, s.StartTime, s.EndTime })
            .ToListAsync(ct);

        foreach (var targetSlot in batch.Schedules)
        {
            var clash = confirmedSchedules.FirstOrDefault(cs =>
                cs.DayOfWeek == targetSlot.DayOfWeek
                && targetSlot.StartTime < cs.EndTime
                && cs.StartTime < targetSlot.EndTime);

            if (clash is not null)
                return ServiceResult.Fail($"Schedule conflict: overlaps with confirmed class {clash.CourseCode}.");
        }

        // 7. Capacity check
        if (batch.EnrolledCount >= batch.MaxCapacity)
            return ServiceResult.Fail($"Batch capacity full (0 seats remaining in {batch.BatchCode}).");

        return ServiceResult.Ok("Eligible");
    }
}