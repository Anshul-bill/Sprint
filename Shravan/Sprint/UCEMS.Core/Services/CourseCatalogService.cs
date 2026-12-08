using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Data;
using UCEMS.Core.DTOs;
using UCEMS.Core.Entities;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Services;

public class CourseCatalogService : ICourseCatalogService
{
    private readonly ApplicationDbContext _db;
    public CourseCatalogService(ApplicationDbContext db) => _db = db;

    public async Task<List<CourseBatch>> GetActiveCatalogAsync(string? search, bool onlyAvailable, CancellationToken ct = default)
    {
        var query = _db.CourseBatches
            .AsNoTracking()
            .Include(b => b.Course).ThenInclude(c => c.Prerequisites).ThenInclude(p => p.RequiredCourse)
            .Include(b => b.Term)
            .Include(b => b.Schedules)
            .Where(b => b.Course.IsActive && b.Term.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b => b.Course.CourseCode.Contains(term) || b.Course.CourseTitle.Contains(term));
        }

        if (onlyAvailable)
            query = query.Where(b => b.EnrolledCount < b.MaxCapacity);

        return await query.OrderBy(b => b.Course.CourseCode).ThenBy(b => b.BatchCode).ToListAsync(ct);
    }

    public async Task<List<Course>> GetAllCoursesAsync(CancellationToken ct = default) =>
        await _db.Courses.AsNoTracking().Include(c => c.Prerequisites).OrderBy(c => c.CourseCode).ToListAsync(ct);

    public async Task<List<AcademicTerm>> GetAllTermsAsync(CancellationToken ct = default) =>
        await _db.AcademicTerms.AsNoTracking().OrderByDescending(t => t.RegistrationStartDate).ToListAsync(ct);

    public async Task<CourseBatch?> GetBatchWithDetailsAsync(int batchId, CancellationToken ct = default) =>
        await _db.CourseBatches
            .AsNoTracking()
            .Include(b => b.Course).ThenInclude(c => c.Prerequisites).ThenInclude(p => p.RequiredCourse)
            .Include(b => b.Term)
            .Include(b => b.Schedules)
            .FirstOrDefaultAsync(b => b.BatchId == batchId, ct);

    //public async Task<ServiceResult<int>> CreateCourseAsync(Course course, List<int>? prerequisiteIds, CancellationToken ct = default)
    //{
    //    _db.Courses.Add(course);
    //    await _db.SaveChangesAsync(ct);

    //    if (prerequisiteIds is { Count: > 0 })
    //    {
    //        foreach (var reqId in prerequisiteIds.Distinct().Where(id => id != course.CourseId))
    //            _db.CoursePrerequisites.Add(new CoursePrerequisite { CourseId = course.CourseId, RequiredCourseId = reqId });
    //        await _db.SaveChangesAsync(ct);
    //    }
    //    return ServiceResult<int>.Ok(course.CourseId, "Course created.");
    //}

    public async Task<ServiceResult> UpdateCourseAsync(Course course, List<int>? prerequisiteIds, CancellationToken ct = default)
    {
        var existing = await _db.Courses.Include(c => c.Prerequisites).FirstOrDefaultAsync(c => c.CourseId == course.CourseId, ct);
        if (existing is null) return ServiceResult.Fail("Course not found.");

        existing.CourseCode = course.CourseCode;
        existing.CourseTitle = course.CourseTitle;
        existing.Description = course.Description;
        existing.Credits = course.Credits;
        existing.IsActive = course.IsActive;

        _db.CoursePrerequisites.RemoveRange(existing.Prerequisites);
        if (prerequisiteIds is { Count: > 0 })
        {
            foreach (var reqId in prerequisiteIds.Distinct().Where(id => id != existing.CourseId))
                _db.CoursePrerequisites.Add(new CoursePrerequisite { CourseId = existing.CourseId, RequiredCourseId = reqId });
        }

        await _db.SaveChangesAsync(ct);
        return ServiceResult.Ok("Course updated.");
    }

    public async Task<ServiceResult> DeactivateCourseAsync(int courseId, CancellationToken ct = default)
    {
        var existing = await _db.Courses.FindAsync(new object[] { courseId }, ct);
        if (existing is null) return ServiceResult.Fail("Course not found.");
        existing.IsActive = false; // Safe deactivation preserves enrollment history
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Ok("Course deactivated.");
    }

    //public async Task<ServiceResult<int>> CreateBatchAsync(CourseBatch batch, List<BatchSchedule> schedules, CancellationToken ct = default)
    //{
    //    _db.CourseBatches.Add(batch);
    //    await _db.SaveChangesAsync(ct);

    //    foreach (var s in schedules)
    //    {
    //        s.BatchId = batch.BatchId;
    //        _db.BatchSchedules.Add(s);
    //    }
    //    await _db.SaveChangesAsync(ct);
    //    return ServiceResult<int>.Ok(batch.BatchId, "Batch created.");
    //}

    public async Task<ServiceResult<int>> CreateCourseAsync(Course course, List<int>? prerequisiteIds, CancellationToken ct = default)
    {
        course.CourseCode = course.CourseCode.Trim().ToUpperInvariant();
        if (await _db.Courses.AnyAsync(c => c.CourseCode == course.CourseCode, ct))
            return ServiceResult<int>.Fail($"Course code '{course.CourseCode}' already exists.");

        try
        {
            _db.Courses.Add(course);
            await _db.SaveChangesAsync(ct);

            if (prerequisiteIds is { Count: > 0 })
            {
                foreach (var reqId in prerequisiteIds.Distinct().Where(id => id != course.CourseId))
                    _db.CoursePrerequisites.Add(new CoursePrerequisite { CourseId = course.CourseId, RequiredCourseId = reqId });
                await _db.SaveChangesAsync(ct);
            }
            return ServiceResult<int>.Ok(course.CourseId, $"Course {course.CourseCode} created.");
        }
        catch (DbUpdateException)
        {
            return ServiceResult<int>.Fail("Could not save course due to a database constraint.");
        }
    }

    public async Task<ServiceResult<int>> CreateBatchAsync(CourseBatch batch, List<BatchSchedule> schedules, CancellationToken ct = default)
    {
        if (schedules.Any(s => s.EndTime <= s.StartTime))
            return ServiceResult<int>.Fail("Schedule End Time must be later than Start Time.");

        if (await _db.CourseBatches.AnyAsync(b => b.TermId == batch.TermId && b.BatchCode == batch.BatchCode, ct))
            return ServiceResult<int>.Fail($"Batch code '{batch.BatchCode}' already exists for this term.");

        try
        {
            _db.CourseBatches.Add(batch);
            await _db.SaveChangesAsync(ct);

            foreach (var s in schedules) { s.BatchId = batch.BatchId; _db.BatchSchedules.Add(s); }
            await _db.SaveChangesAsync(ct);
            return ServiceResult<int>.Ok(batch.BatchId, $"Batch {batch.BatchCode} saved.");
        }
        catch (DbUpdateException)
        {
            return ServiceResult<int>.Fail("Could not save batch. Check Term, Capacity, and Schedule values.");
        }
    }
}