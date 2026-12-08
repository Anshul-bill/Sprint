using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCEMS.Core.Constants;
using UCEMS.Core.Services.Interfaces;
using UCEMS.Web.ViewModels;

namespace UCEMS.Web.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class EnrollmentsController : Controller
{
    private readonly IEnrollmentService _enrollmentService;
    private readonly ICourseCatalogService _catalogService;

    public EnrollmentsController(IEnrollmentService enrollmentService, ICourseCatalogService catalogService)
    {
        _enrollmentService = enrollmentService;
        _catalogService = catalogService;
    }

    // ALWAYS read StudentId from logged-in cookie — NEVER from form input!
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var list = await _enrollmentService.GetStudentEnrollmentsAsync(CurrentUserId, ct);
        return View(list);
    }


    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(EnrollmentDraftViewModel model, string submitAction, CancellationToken ct)
    {
        var draftRes = await _enrollmentService.CreateDraftAsync(CurrentUserId, model.BatchId, ct);
        if (!draftRes.Succeeded) { TempData["Error"] = draftRes.Message; return RedirectToAction(nameof(Index)); }

        if (submitAction == "draft")
        {
            TempData["Success"] = "Draft saved. You can edit or submit it anytime before registration closes.";
            return RedirectToAction(nameof(Index));
        }

        return await Submit(draftRes.Data, model.EvidenceFile, ct);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EnrollmentDraftViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(Apply), new { batchId = model.BatchId });
        var result = await _enrollmentService.CreateDraftAsync(CurrentUserId, model.BatchId, ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _enrollmentService.DeleteDraftAsync(CurrentUserId, id, ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int id, IFormFile? evidenceFile, CancellationToken ct)
    {
        Stream? stream = null;
        string? fileName = null;
        if (evidenceFile is { Length: > 0 })
        {
            if (evidenceFile.Length > 5 * 1024 * 1024)
            {
                TempData["Error"] = "Evidence file must be 5 MB or smaller.";
                return RedirectToAction(nameof(Index));
            }
            stream = evidenceFile.OpenReadStream();
            fileName = evidenceFile.FileName;
        }

        await using (stream)
        {
            var result = await _enrollmentService.SubmitDraftAsync(CurrentUserId, id, stream, fileName, ct);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Request submitted (Tracking ID: {result.Data}). Checks are in progress."
                : result.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(int id, CancellationToken ct)
    {
        var result = await _enrollmentService.WithdrawAsync(CurrentUserId, id, ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}