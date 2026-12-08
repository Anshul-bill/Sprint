using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCEMS.Core.Constants;
using UCEMS.Core.Services.Interfaces;
using UCEMS.Web.ViewModels;

namespace UCEMS.Web.Controllers;

[Authorize(Roles = AppRoles.AcademicAdmin)]
public class EnrollmentReviewController : Controller
{
    private readonly IEnrollmentReviewService _reviewService;

    public EnrollmentReviewController(IEnrollmentReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    private string CurrentAdminId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var pending = await _reviewService.GetPendingReviewsAsync(ct);
        return View(pending);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(EnrollmentDecisionViewModel model, CancellationToken ct)
    {
        var res = await _reviewService.AdminDecideAsync(
            model.EnrollmentId, CurrentAdminId, approve: true, model.Reason, ct);

        TempData[res.Succeeded ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(EnrollmentDecisionViewModel model, CancellationToken ct)
    {
        var res = await _reviewService.AdminDecideAsync(
            model.EnrollmentId, CurrentAdminId, approve: false, model.Reason, ct);

        TempData[res.Succeeded ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}