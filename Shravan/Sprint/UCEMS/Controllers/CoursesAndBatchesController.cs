using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Constants;
using UCEMS.Core.Data;
using UCEMS.Core.Entities;
using UCEMS.Core.Services.Interfaces;
using UCEMS.Web.ViewModels;

namespace UCEMS.Web.Controllers;

[Authorize]
public class CoursesAndBatchesController : Controller
{
    private readonly ICourseCatalogService _catalog;
    private readonly ApplicationDbContext _db;

    public CoursesAndBatchesController(ICourseCatalogService catalog, ApplicationDbContext db)
    {
        _db = db;
        _catalog = catalog;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, bool onlyAvailable = false, CancellationToken ct = default)
    {
        ViewBag.Search = search;
        ViewBag.OnlyAvailable = onlyAvailable;
        if (User.IsInRole(AppRoles.Student))
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            ViewBag.CompletedCourseIds = await _db.StudentCompletedCourses
                .AsNoTracking().Where(sc => sc.StudentId == uid).Select(sc => sc.CourseId).ToListAsync(ct);
        }
        return View(await _catalog.GetActiveCatalogAsync(search, onlyAvailable, ct));
    }

    [HttpGet, Authorize(Roles = AppRoles.AcademicAdmin)]
    public async Task<IActionResult> Upsert(CancellationToken ct)
    {
        ViewBag.Terms = await _catalog.GetAllTermsAsync(ct);
        ViewBag.Courses = await _catalog.GetAllCoursesAsync(ct);
        return View(new CourseBatchUpsertViewModel());
    }

    [HttpPost, Authorize(Roles = AppRoles.AcademicAdmin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(CourseBatchUpsertViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Terms = await _catalog.GetAllTermsAsync(ct);
            ViewBag.Courses = await _catalog.GetAllCoursesAsync(ct);
            return View(vm);
        }

        var normalizedCode = vm.CourseCode.Trim().ToUpperInvariant();
        var existingCourse = await _db.Courses.FirstOrDefaultAsync(c => c.CourseCode == normalizedCode, ct);

        int courseId;
        if (existingCourse is not null)
        {
            if (!existingCourse.IsActive)
            {
                existingCourse.IsActive = true;
                await _db.SaveChangesAsync(ct);
            }
            courseId = existingCourse.CourseId;
        }
        else
        {
            var course = new Course
            {
                CourseCode = normalizedCode,
                CourseTitle = vm.CourseTitle.Trim(),
                Credits = vm.Credits,
                IsActive = true
            };
            var prereqs = vm.PrerequisiteCourseId.HasValue ? new List<int> { vm.PrerequisiteCourseId.Value } : null;
            var cRes = await _catalog.CreateCourseAsync(course, prereqs, ct);
            if (!cRes.Succeeded)
            {
                ModelState.AddModelError(string.Empty, cRes.Message);
                ViewBag.Terms = await _catalog.GetAllTermsAsync(ct);
                ViewBag.Courses = await _catalog.GetAllCoursesAsync(ct);
                return View(vm);
            }
            courseId = cRes.Data;
        }

        var batch = new CourseBatch
        {
            CourseId = courseId,
            TermId = vm.TermId,
            BatchCode = vm.BatchCode.Trim(),
            InstructorName = vm.InstructorName.Trim(),
            MaxCapacity = vm.MaxCapacity,
            RequiresManualApproval = vm.RequiresManualApproval
        };
        var schedules = new List<BatchSchedule>
        {
            new() { DayOfWeek = vm.DayOfWeek, StartTime = vm.StartTime, EndTime = vm.EndTime, RoomNumber = vm.RoomNumber }
        };

        var bRes = await _catalog.CreateBatchAsync(batch, schedules, ct);
        if (!bRes.Succeeded)
        {
            ModelState.AddModelError(string.Empty, bRes.Message);
            ViewBag.Terms = await _catalog.GetAllTermsAsync(ct);
            ViewBag.Courses = await _catalog.GetAllCoursesAsync(ct);
            return View(vm);
        }

        TempData["Success"] = $"Course {normalizedCode} and Batch {batch.BatchCode} saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = AppRoles.AcademicAdmin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Course course, List<int>? prerequisiteIds, CancellationToken ct)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(Index));
        var res = await _catalog.CreateCourseAsync(course, prerequisiteIds, ct);
        TempData[res.Succeeded ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = AppRoles.AcademicAdmin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var res = await _catalog.DeactivateCourseAsync(id, ct);
        TempData[res.Succeeded ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}