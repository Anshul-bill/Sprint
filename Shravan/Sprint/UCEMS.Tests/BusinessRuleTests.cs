using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UCEMS.Core.Constants;
using UCEMS.Core.DTOs;
using UCEMS.Core.Services.Interfaces;
using UCEMS.Tests.Infrastructure;

namespace UCEMS.Tests;

/// <summary>
/// Business rule scenarios (T05–T08, T10, T11) run through the app's real DI container, services and database.
/// Without <c>Blob:ServiceUri</c> the app uses the local dispatcher, so a submit is processed immediately.
/// </summary>
public class BusinessRuleTests(UcemsAppFactory app) : IClassFixture<UcemsAppFactory>
{
    // ---------- T05: unmet prerequisite ----------

    [Fact(DisplayName = "T05 CS-210 request without CS-101 is rejected with the missing prerequisite")]
    public async Task T05_UnmetPrerequisiteRejected()
    {
        var cs210 = await TestData.GetCs210BatchAsync(app);
        var student = await TestData.CreateStudentAsync(app);

        var (enrollmentId, submitted, _) = await TestData.ApplyAsync(app, student.Id, cs210.BatchId);

        Assert.True(submitted);
        var request = await TestData.GetEnrollmentAsync(app, enrollmentId);
        Assert.Equal(EnrollmentStatus.Rejected, request.Status);
        Assert.Contains("Missing prerequisite(s): CS-101", request.DecisionReason);
        Assert.Equal(0, await TestData.GetEnrolledCountAsync(app, cs210.BatchId));
    }

    // ---------- T06: closed registration ----------

    [Fact(DisplayName = "T06 Submitting after the registration window closes is blocked")]
    public async Task T06_ClosedRegistrationBlocked()
    {
        var closedTerm = await TestData.CreateTermAsync(app, registrationStartDays: -20, registrationEndDays: -10, withdrawalDeadlineDays: -5);
        var batch = await TestData.CreateBatchAsync(app, closedTerm.TermId);
        var student = await TestData.CreateStudentAsync(app);

        var (enrollmentId, submitted, message) = await TestData.ApplyAsync(app, student.Id, batch.BatchId);

        Assert.False(submitted);
        Assert.Equal("Registration window is closed.", message);
        Assert.Equal(EnrollmentStatus.Draft, (await TestData.GetEnrollmentAsync(app, enrollmentId)).Status);

        using var scope = app.Services.CreateScope();
        var eligibility = await scope.ServiceProvider.GetRequiredService<IEnrollmentEligibilityService>()
            .ValidateEligibilityAsync(student.Id, batch.BatchId);
        Assert.False(eligibility.Succeeded);
        Assert.Contains("is closed", eligibility.Message);
    }

    // ---------- T07: duplicate active request ----------

    [Fact(DisplayName = "T07 A second active request for the same batch is blocked")]
    public async Task T07_DuplicateActiveRequestBlocked()
    {
        var term = await TestData.GetSeededTermAsync(app);
        var batch = await TestData.CreateBatchAsync(app, term.TermId);
        var student = await TestData.CreateStudentAsync(app);
        var (first, _, _) = await TestData.ApplyAsync(app, student.Id, batch.BatchId);
        Assert.Equal(EnrollmentStatus.Confirmed, (await TestData.GetEnrollmentAsync(app, first)).Status);

        using (var scope = app.Services.CreateScope())
        {
            var eligibility = await scope.ServiceProvider.GetRequiredService<IEnrollmentEligibilityService>()
                .ValidateEligibilityAsync(student.Id, batch.BatchId);
            Assert.False(eligibility.Succeeded);
            Assert.Contains("already have an active or confirmed enrollment", eligibility.Message);
        }

        // The UX_ActiveStudentBatchEnrollment unique index is the final guard if a second submit gets through.
        try { await TestData.ApplyAsync(app, student.Id, batch.BatchId); }
        catch (DbUpdateException) { }

        await using var db = app.CreateDbContext();
        var activeStatuses = new[] { EnrollmentStatus.Submitted, EnrollmentStatus.PendingReview, EnrollmentStatus.Confirmed };
        var activeCount = await db.EnrollmentRequests.CountAsync(r =>
            r.StudentId == student.Id && r.BatchId == batch.BatchId && activeStatuses.Contains(r.Status));
        Assert.Equal(1, activeCount);
        Assert.Equal(1, await TestData.GetEnrolledCountAsync(app, batch.BatchId));
    }

    // ---------- T08: schedule overlap ----------

    [Fact(DisplayName = "T08 A batch overlapping a confirmed class is rejected; back-to-back slots are allowed")]
    public async Task T08_ScheduleOverlapRejected()
    {
        var term = await TestData.GetSeededTermAsync(app);
        var monday1000 = await TestData.CreateBatchAsync(app, term.TermId, day: 1, start: new(10, 0, 0), end: new(11, 30, 0));
        var monday1100 = await TestData.CreateBatchAsync(app, term.TermId, day: 1, start: new(11, 0, 0), end: new(12, 0, 0));
        var monday1130 = await TestData.CreateBatchAsync(app, term.TermId, day: 1, start: new(11, 30, 0), end: new(12, 30, 0));
        var student = await TestData.CreateStudentAsync(app);

        var (confirmed, _, _) = await TestData.ApplyAsync(app, student.Id, monday1000.BatchId);
        var (overlapping, _, _) = await TestData.ApplyAsync(app, student.Id, monday1100.BatchId);
        var (backToBack, _, _) = await TestData.ApplyAsync(app, student.Id, monday1130.BatchId);

        Assert.Equal(EnrollmentStatus.Confirmed, (await TestData.GetEnrollmentAsync(app, confirmed)).Status);

        var rejected = await TestData.GetEnrollmentAsync(app, overlapping);
        Assert.Equal(EnrollmentStatus.Rejected, rejected.Status);
        Assert.Contains("Schedule conflict", rejected.DecisionReason);

        Assert.Equal(EnrollmentStatus.Confirmed, (await TestData.GetEnrollmentAsync(app, backToBack)).Status);
    }

    // ---------- T10: malformed JSON and duplicate Event Grid delivery ----------

    [Theory(DisplayName = "T10a Malformed submission JSON never yields a usable submission id")]
    [InlineData("{ not json")]
    [InlineData("{\"SubmissionIdentifier\":\"not-a-guid\"}")]
    [InlineData("{}")]
    [InlineData("null")]
    public void T10a_MalformedJsonHasNoSubmissionId(string body)
    {
        Guid id;
        try
        {
            id = JsonSerializer.Deserialize<EnrollmentSubmissionBlobDto>(body, JsonSerializerOptions.Web)?.SubmissionIdentifier ?? Guid.Empty;
        }
        catch (JsonException)
        {
            id = Guid.Empty;
        }

        Assert.Equal(Guid.Empty, id);
    }

    [Fact(DisplayName = "T10b Unknown or empty submission ids fail without changing data")]
    public async Task T10b_UnknownSubmissionIdFailsSafely()
    {
        await using var before = app.CreateDbContext();
        var historyBefore = await before.EnrollmentHistoryLogs.CountAsync();

        using var scope = app.Services.CreateScope();
        var review = scope.ServiceProvider.GetRequiredService<IEnrollmentReviewService>();
        var empty = await review.ProcessSubmissionAsync(Guid.Empty);
        var unknown = await review.ProcessSubmissionAsync(Guid.NewGuid());

        Assert.False(empty.Succeeded);
        Assert.False(unknown.Succeeded);
        Assert.Equal("Submission identifier not found.", unknown.Message);

        await using var after = app.CreateDbContext();
        Assert.Equal(historyBefore, await after.EnrollmentHistoryLogs.CountAsync());
    }

    [Fact(DisplayName = "T10c Duplicate Event Grid delivery is processed once (one seat, one history entry)")]
    public async Task T10c_DuplicateDeliveryIsIdempotent()
    {
        var term = await TestData.GetSeededTermAsync(app);
        var batch = await TestData.CreateBatchAsync(app, term.TermId);
        var student = await TestData.CreateStudentAsync(app);
        var submissionId = await TestData.InsertSubmittedRequestAsync(app, student.Id, batch.BatchId);

        ServiceResult<string> first, second;
        using (var scope = app.Services.CreateScope())
            first = await scope.ServiceProvider.GetRequiredService<IEnrollmentReviewService>().ProcessSubmissionAsync(submissionId);
        using (var scope = app.Services.CreateScope())
            second = await scope.ServiceProvider.GetRequiredService<IEnrollmentReviewService>().ProcessSubmissionAsync(submissionId);

        Assert.Equal(EnrollmentStatus.Confirmed, first.Data);
        Assert.True(second.Succeeded);
        Assert.Equal(EnrollmentStatus.Confirmed, second.Data);
        Assert.Contains("idempotent skip", second.Message);
        Assert.Equal(1, await TestData.GetEnrolledCountAsync(app, batch.BatchId));

        var request = await TestData.GetEnrollmentAsync(app, submissionId);
        await using var db = app.CreateDbContext();
        Assert.Equal(1, await db.EnrollmentHistoryLogs.CountAsync(h =>
            h.EnrollmentId == request.EnrollmentId && h.PreviousStatus == EnrollmentStatus.Submitted));
    }

    // ---------- T11: withdrawal before / after deadline ----------

    [Fact(DisplayName = "T11a Withdrawal before the deadline succeeds and releases the seat")]
    public async Task T11a_WithdrawBeforeDeadline()
    {
        var term = await TestData.GetSeededTermAsync(app);
        var batch = await TestData.CreateBatchAsync(app, term.TermId, capacity: 1);
        var student = await TestData.CreateStudentAsync(app);
        var (enrollmentId, _, _) = await TestData.ApplyAsync(app, student.Id, batch.BatchId);
        Assert.Equal(1, await TestData.GetEnrolledCountAsync(app, batch.BatchId));

        using var scope = app.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IEnrollmentService>().WithdrawAsync(student.Id, enrollmentId);

        Assert.True(result.Succeeded, result.Message);
        Assert.Equal(EnrollmentStatus.Withdrawn, (await TestData.GetEnrollmentAsync(app, enrollmentId)).Status);
        Assert.Equal(0, await TestData.GetEnrolledCountAsync(app, batch.BatchId));
    }

    [Fact(DisplayName = "T11b Withdrawal after the deadline is refused and the seat is kept")]
    public async Task T11b_WithdrawAfterDeadline()
    {
        var term = await TestData.CreateTermAsync(app, registrationStartDays: -5, registrationEndDays: 30, withdrawalDeadlineDays: -1);
        var batch = await TestData.CreateBatchAsync(app, term.TermId);
        var student = await TestData.CreateStudentAsync(app);
        var (enrollmentId, _, _) = await TestData.ApplyAsync(app, student.Id, batch.BatchId);
        Assert.Equal(EnrollmentStatus.Confirmed, (await TestData.GetEnrollmentAsync(app, enrollmentId)).Status);

        using var scope = app.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IEnrollmentService>().WithdrawAsync(student.Id, enrollmentId);

        Assert.False(result.Succeeded);
        Assert.Equal("Withdrawal deadline has passed.", result.Message);
        Assert.Equal(EnrollmentStatus.Confirmed, (await TestData.GetEnrollmentAsync(app, enrollmentId)).Status);
        Assert.Equal(1, await TestData.GetEnrolledCountAsync(app, batch.BatchId));
    }
}
