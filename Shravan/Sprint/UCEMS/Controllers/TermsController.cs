using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCEMS.Core.Constants;
using UCEMS.Core.Entities;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Web.Controllers;

/// <summary>
/// Academic Admin management of academic terms.
/// </summary>
[Authorize(Roles = AppRoles.AcademicAdmin)]
public class TermsController : Controller
{
    private readonly IAcademicTermService _terms;
    public TermsController(IAcademicTermService terms) => _terms = terms;

    /// <summary>
    /// Lists all terms, newest first.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _terms.GetAllAsync(ct));

    /// <summary>
    /// Creates an active term. Dates are stored as UTC.
    /// </summary>
    /// <param name="termName">Unique term name, e.g. "Spring 2026".</param>
    /// <param name="registrationStartDate">First day students can submit requests.</param>
    /// <param name="registrationEndDate">Last day students can submit requests; must be after the start date.</param>
    /// <param name="withdrawalDeadline">Last day students can withdraw; cannot be before the start date.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string termName, DateTime registrationStartDate, DateTime registrationEndDate, DateTime withdrawalDeadline, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(termName))
        {
            TempData["Error"] = "Term name is required.";
            return RedirectToAction(nameof(Index));
        }

        var term = new AcademicTerm
        {
            TermName = termName,
            RegistrationStartDate = DateTime.SpecifyKind(registrationStartDate, DateTimeKind.Utc),
            RegistrationEndDate = DateTime.SpecifyKind(registrationEndDate, DateTimeKind.Utc),
            WithdrawalDeadline = DateTime.SpecifyKind(withdrawalDeadline, DateTimeKind.Utc),
            IsActive = true
        };

        var res = await _terms.CreateTermAsync(term, ct);
        TempData[res.Succeeded ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Activates or deactivates a term.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken ct)
    {
        var res = await _terms.ToggleActiveAsync(id, ct);
        TempData[res.Succeeded ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}