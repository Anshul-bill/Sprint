using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Data;
using UCEMS.Core.DTOs;
using UCEMS.Core.Entities;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Services;

/// <inheritdoc cref="IAcademicTermService"/>
public class AcademicTermService : IAcademicTermService
{
    private readonly ApplicationDbContext _db;
    public AcademicTermService(ApplicationDbContext db) => _db = db;

    /// <inheritdoc/>
    public async Task<List<AcademicTerm>> GetAllAsync(CancellationToken ct = default) =>
        await _db.AcademicTerms.AsNoTracking().OrderByDescending(t => t.RegistrationStartDate).ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<AcademicTerm?> GetActiveTermAsync(CancellationToken ct = default) =>
        await _db.AcademicTerms.AsNoTracking().FirstOrDefaultAsync(t => t.IsActive, ct);

    /// <inheritdoc/>
    public async Task<ServiceResult<int>> CreateTermAsync(AcademicTerm term, CancellationToken ct = default)
    {
        term.TermName = term.TermName.Trim();
        if (term.RegistrationEndDate <= term.RegistrationStartDate)
            return ServiceResult<int>.Fail("Registration End Date must be after Start Date.");

        if (term.WithdrawalDeadline < term.RegistrationStartDate)
            return ServiceResult<int>.Fail("Withdrawal Deadline cannot be before Registration Start Date.");

        if (await _db.AcademicTerms.AnyAsync(t => t.TermName == term.TermName, ct))
            return ServiceResult<int>.Fail($"Academic Term '{term.TermName}' already exists.");

        _db.AcademicTerms.Add(term);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<int>.Ok(term.TermId, $"Term '{term.TermName}' created.");
    }

    /// <inheritdoc/>
    public async Task<ServiceResult> ToggleActiveAsync(int termId, CancellationToken ct = default)
    {
        var term = await _db.AcademicTerms.FindAsync(new object[] { termId }, ct);
        if (term is null) return ServiceResult.Fail("Term not found.");
        term.IsActive = !term.IsActive;
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Ok($"Term '{term.TermName}' is now {(term.IsActive ? "Active" : "Inactive")}.");
    }
}