using UCEMS.Core.DTOs;
using UCEMS.Core.Entities;

namespace UCEMS.Core.Services.Interfaces;

public interface IAcademicTermService
{
    Task<List<AcademicTerm>> GetAllAsync(CancellationToken ct = default);
    Task<AcademicTerm?> GetActiveTermAsync(CancellationToken ct = default);
    Task<ServiceResult<int>> CreateTermAsync(AcademicTerm term, CancellationToken ct = default);
    Task<ServiceResult> ToggleActiveAsync(int termId, CancellationToken ct = default);
}