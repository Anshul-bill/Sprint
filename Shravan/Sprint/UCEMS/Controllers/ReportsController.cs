
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCEMS.Core.Constants;
using UCEMS.Core.Services.Interfaces;

/// <summary>
/// Academic Admin capacity reports.
/// </summary>
[Authorize(Roles = AppRoles.AcademicAdmin)]
public class ReportsController : Controller
{
    private readonly IReportingService _reportingService;
    private readonly ICourseCatalogService _catalog;

    public ReportsController(IReportingService reportingService, ICourseCatalogService catalog) {
        _catalog = catalog;
        _reportingService = reportingService; 
    }

    /// <summary>
    /// Shows the batch capacity report.
    /// </summary>
    /// <param name="termId">Optional term filter; <c>null</c> shows all terms.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    public async Task<IActionResult> Capacity(int? termId, CancellationToken ct)
    {
        ViewBag.Terms = await _catalog.GetAllTermsAsync(ct);
        ViewBag.SelectedTermId = termId;
        return View(await _reportingService.GetCapacityReportAsync(termId, ct));
    }

    /// <summary>
    /// Downloads the batch capacity report as a CSV file.
    /// </summary>
    /// <param name="termId">Optional term filter; <c>null</c> exports all terms.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    public async Task<IActionResult> ExportCsv(int? termId, CancellationToken ct)
    {
        var rows = await _reportingService.GetCapacityReportAsync(termId, ct);
        var sb = new System.Text.StringBuilder("Term,CourseCode,CourseTitle,BatchCode,Capacity,Confirmed,Pending,Available,Utilization%\n");
        foreach (var r in rows)
            sb.AppendLine($"\"{r.TermName}\",{r.CourseCode},\"{r.CourseTitle}\",{r.BatchCode},{r.MaxCapacity},{r.ConfirmedCount},{r.PendingCount},{r.AvailableSeats},{r.UtilizationPercent}");
        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "UCEMS_CapacityReport.csv");
    }
}