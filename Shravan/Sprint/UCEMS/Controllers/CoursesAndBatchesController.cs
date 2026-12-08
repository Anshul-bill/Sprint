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
    public CoursesAndBatchesController(ICourseCatalogService catalog, ApplicationDbContext db) {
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
            var uid = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)!;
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
        var course = new Course { CourseCode = vm.CourseCode.Trim(), CourseTitle = vm.CourseTitle.Trim(), Credits = vm.Credits, IsActive = true };
        var prereqs = vm.PrerequisiteCourseId.HasValue ? new List<int> { vm.PrerequisiteCourseId.Value } : null;
        var cRes = await _catalog.CreateCourseAsync(course, prereqs, ct);
        if (!cRes.Succeeded) { TempData["Error"] = cRes.Message; return RedirectToAction(nameof(Index)); }

        var batch = new CourseBatch
        {
            CourseId = cRes.Data,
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
        await _catalog.CreateBatchAsync(batch, schedules, ct);
        TempData["Success"] = $"Course {vm.CourseCode} and Batch {vm.BatchCode} saved.";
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
