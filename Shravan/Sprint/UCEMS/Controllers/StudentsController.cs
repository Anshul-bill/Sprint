using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Constants;
using UCEMS.Core.Data;
using UCEMS.Core.Entities;

namespace UCEMS.Web.Controllers;

[Authorize(Roles = AppRoles.AcademicAdmin)]
public class StudentsController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public StudentsController(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var students = await _userManager.GetUsersInRoleAsync(AppRoles.Student);
        ViewBag.AllCourses = await _db.Courses.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.CourseCode).ToListAsync();
        return View(students);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user); // Forces cookie refresh if deactivated
        TempData["Success"] = $"{user.FullName} is now {(user.IsActive ? "Active" : "Inactive")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCompletedCourse(string studentId, int courseId, string grade, CancellationToken ct)
    {
        var exists = await _db.StudentCompletedCourses.AnyAsync(sc => sc.StudentId == studentId && sc.CourseId == courseId, ct);
        if (!exists)
        {
            _db.StudentCompletedCourses.Add(new StudentCompletedCourse
            {
                StudentId = studentId,
                CourseId = courseId,
                Grade = grade.Trim(),
                CompletedDate = DateOnly.FromDateTime(DateTime.UtcNow)
            });
            await _db.SaveChangesAsync(ct);
        }
        return RedirectToAction(nameof(Index));
    }
}