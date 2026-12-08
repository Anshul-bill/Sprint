using UCEMS.Core.DTOs;
using UCEMS.Core.Entities;

namespace UCEMS.Core.Services.Interfaces;

/// <summary>
/// Manages academic terms and their registration and withdrawal dates.
/// </summary>
public interface IAcademicTermService
{
    Task<List<AcademicTerm>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets the first active term.
    /// </summary>
    /// <returns>The active term, or <c>null</c> if none is active.</returns>
    Task<AcademicTerm?> GetActiveTermAsync(CancellationToken ct = default);

    /// <summary>
    /// Creates a term after checking that registration ends after it starts, the withdrawal deadline
    /// is not before registration starts, and the term name is unique.
    /// </summary>
    /// <returns>The new term id, or a failure describing the broken rule.</returns>
    Task<ServiceResult<int>> CreateTermAsync(AcademicTerm term, CancellationToken ct = default);

    /// <summary>
    /// Switches a term between active and inactive.
    /// </summary>
    Task<ServiceResult> ToggleActiveAsync(int termId, CancellationToken ct = default);
}
