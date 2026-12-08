using Moq;
using UCEMS.Core.Constants;
using UCEMS.Core.DTOs;
using UCEMS.Core.Services;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Tests.UnitTests;

/// <summary>
/// <see cref="EnrollmentReviewService"/> with the eligibility rules mocked, so each test controls the eligibility outcome.
/// </summary>
public sealed class EnrollmentReviewServiceMoqTests : IDisposable
{
    private readonly UnitTestDb _db = new();
    private readonly Mock<IEnrollmentEligibilityService> _eligibility = new();

    private EnrollmentReviewService CreateService() => new(_db.Context, _eligibility.Object);

    private void EligibilityReturns(ServiceResult result) =>
        _eligibility.Setup(e => e.ValidateEligibilityAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    [Fact(DisplayName = "Moq T05: failed eligibility rejects with that reason and keeps the seat free")]
    public async Task Process_Ineligible_Rejected()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Submitted);
        EligibilityReturns(ServiceResult.Fail("Eligibility check failed: Missing prerequisite(s): CS-101."));

        var result = await CreateService().ProcessSubmissionAsync(request.SubmissionIdentifier);

        Assert.Equal(EnrollmentStatus.Rejected, result.Data);
        var saved = await _db.ReloadAsync(request.EnrollmentId);
        Assert.Equal("Eligibility check failed: Missing prerequisite(s): CS-101.", saved.DecisionReason);
        Assert.Equal(0, saved.Batch.EnrolledCount);
    }

    [Fact(DisplayName = "Moq: eligible request is confirmed and takes one seat")]
    public async Task Process_Eligible_Confirmed()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Submitted);
        EligibilityReturns(ServiceResult.Ok("Eligible"));

        var result = await CreateService().ProcessSubmissionAsync(request.SubmissionIdentifier);

        Assert.Equal(EnrollmentStatus.Confirmed, result.Data);
        Assert.Equal(1, (await _db.ReloadAsync(request.EnrollmentId)).Batch.EnrolledCount);
        _eligibility.Verify(e => e.ValidateEligibilityAsync(request.StudentId, request.BatchId, request.EnrollmentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Moq: eligible request on a manual-approval batch waits for admin review without taking a seat")]
    public async Task Process_ManualApproval_PendingReview()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Submitted, requiresManualApproval: true);
        EligibilityReturns(ServiceResult.Ok("Eligible"));

        var result = await CreateService().ProcessSubmissionAsync(request.SubmissionIdentifier);

        Assert.Equal(EnrollmentStatus.PendingReview, result.Data);
        Assert.Equal(0, (await _db.ReloadAsync(request.EnrollmentId)).Batch.EnrolledCount);
    }

    [Fact(DisplayName = "Moq T10: duplicate delivery runs the eligibility check only once")]
    public async Task Process_DuplicateDelivery_CheckedOnce()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Submitted);
        EligibilityReturns(ServiceResult.Ok("Eligible"));
        var service = CreateService();

        await service.ProcessSubmissionAsync(request.SubmissionIdentifier);
        var replay = await service.ProcessSubmissionAsync(request.SubmissionIdentifier);

        Assert.Contains("idempotent skip", replay.Message);
        Assert.Equal(1, (await _db.ReloadAsync(request.EnrollmentId)).Batch.EnrolledCount);
        _eligibility.Verify(e => e.ValidateEligibilityAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Moq: admin rejection without a reason is refused before any check runs")]
    public async Task AdminReject_WithoutReason_Refused()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.PendingReview);

        var result = await CreateService().AdminDecideAsync(request.EnrollmentId, "admin-1", approve: false, reason: " ");

        Assert.False(result.Succeeded);
        Assert.Equal(EnrollmentStatus.PendingReview, (await _db.ReloadAsync(request.EnrollmentId)).Status);
        _eligibility.VerifyNoOtherCalls();
    }

    public void Dispose() => _db.Dispose();
}
