using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Constants;
using UCEMS.Core.Data;
using UCEMS.Core.Entities;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Web.Controllers;

// TEMPORARY DEV-ONLY TESTER — Delete this file + Views/DevTest/Index.cshtml after UI is integrated!
/// <summary>
/// Development-only page that smoke-tests the enrollment rules. Returns 404 outside Development.
/// </summary>
[AllowAnonymous]
public class DevTestController : Controller
{
    private readonly IWebHostEnvironment _env;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEnrollmentService _enrollmentService;
    private readonly IEnrollmentReviewService _reviewService;

    public DevTestController(
        IWebHostEnvironment env,
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IEnrollmentService enrollmentService,
        IEnrollmentReviewService reviewService)
    {
        _env = env;
        _db = db;
        _userManager = userManager;
        _enrollmentService = enrollmentService;
        _reviewService = reviewService;
    }

    /// <summary>
    /// Shows the smoke test page.
    /// </summary>
    [HttpGet]
    public IActionResult Index()
    {
        if (!_env.IsDevelopment()) return NotFound();
        return View();
    }

    /// <summary>
    /// Resets CS-210 batch B-01 to 1 seat, then runs the missing prerequisite, last seat, idempotent replay, batch full and withdrawal scenarios and shows the results.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> RunBackendSmokeTest(CancellationToken ct)
    {
        if (!_env.IsDevelopment()) return NotFound();
        var log = new List<string>();

        // 1. Create two test students (Student A has CS-101, Student B also has CS-101)
        var s1 = await EnsureTestStudentAsync("student1@test.edu", "STU-001", "Student One", true);
        var s2 = await EnsureTestStudentAsync("student2@test.edu", "STU-002", "Student Two", true);
        var sNoPrereq = await EnsureTestStudentAsync("student3@test.edu", "STU-003", "Student NoPrereq", false);

        var batch = await _db.CourseBatches.Include(b => b.Course)
            .FirstAsync(b => b.Course.CourseCode == "CS-210", ct);

        // Reset CS-210 batch for repeatable smoke test
        var oldReqs = await _db.EnrollmentRequests.Where(r => r.BatchId == batch.BatchId).ToListAsync(ct);
        _db.EnrollmentRequests.RemoveRange(oldReqs);
        batch.EnrolledCount = 0;
        batch.MaxCapacity = 1;
        await _db.SaveChangesAsync(ct);
        log.Add("PASS [Setup]: Reset CS-210 Batch B-01 (1 seat left).");

        // 2. Test Unmet Prerequisite (Student 3)
        var d3 = await _enrollmentService.CreateDraftAsync(sNoPrereq.Id, batch.BatchId, ct);
        var sub3 = await _enrollmentService.SubmitDraftAsync(sNoPrereq.Id, d3.Data, null, null, ct);
        var p3 = await _reviewService.ProcessSubmissionAsync(sub3.Data, ct);
        log.Add($"TEST [Prereq Missing]: Status={p3.Data} | Reason={p3.Message}");

        // 3. Test Eligible Student 1 takes the LAST seat
        var d1 = await _enrollmentService.CreateDraftAsync(s1.Id, batch.BatchId, ct);
        var sub1 = await _enrollmentService.SubmitDraftAsync(s1.Id, d1.Data, null, null, ct);
        var p1 = await _reviewService.ProcessSubmissionAsync(sub1.Data, ct);
        log.Add($"TEST [CS-210 Last Seat - Student 1]: Status={p1.Data} | Reason={p1.Message}");

        // 4. Test Idempotency (same event fired twice must NOT consume 2 seats!)
        var p1Repeat = await _reviewService.ProcessSubmissionAsync(sub1.Data, ct);
        log.Add($"TEST [Idempotent Replay]: Status={p1Repeat.Data} | Note={p1Repeat.Message}");

        // 5. Test Eligible Student 2 rejected because batch is now FULL
        var d2 = await _enrollmentService.CreateDraftAsync(s2.Id, batch.BatchId, ct);
        var sub2 = await _enrollmentService.SubmitDraftAsync(s2.Id, d2.Data, null, null, ct);
        var p2 = await _reviewService.ProcessSubmissionAsync(sub2.Data, ct);
        log.Add($"TEST [CS-210 Batch Full - Student 2]: Status={p2.Data} | Reason={p2.Message}");

        // 6. Test Withdrawal releases the seat atomically
        var w1 = await _enrollmentService.WithdrawAsync(s1.Id, d1.Data, ct);
        var updatedBatch = await _db.CourseBatches.AsNoTracking().FirstAsync(b => b.BatchId == batch.BatchId, ct);
        log.Add($"TEST [Withdraw]: {w1.Message} | EnrolledCount is now {updatedBatch.EnrolledCount} (expected 0).");

        ViewBag.Results = log;
        return View("Index");
    }

    private async Task<ApplicationUser> EnsureTestStudentAsync(string email, string roll, string name, bool giveCs101)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, FullName = name, StudentRollNumber = roll, IsActive = true };
            await _userManager.CreateAsync(user, "Student@123");
            await _userManager.AddToRoleAsync(user, AppRoles.Student);
        }
        if (giveCs101)
        {
            var cs101 = await _db.Courses.FirstAsync(c => c.CourseCode == "CS-101");
            if (!await _db.StudentCompletedCourses.AnyAsync(sc => sc.StudentId == user.Id && sc.CourseId == cs101.CourseId))
            {
                _db.StudentCompletedCourses.Add(new StudentCompletedCourse
                {
                    StudentId = user.Id,
                    CourseId = cs101.CourseId,
                    Grade = "A",
                    CompletedDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6))
                });
                await _db.SaveChangesAsync();
            }
        }
        return user;
    }
}