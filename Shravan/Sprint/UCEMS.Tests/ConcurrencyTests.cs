using Microsoft.Extensions.DependencyInjection;
using UCEMS.Core.Constants;
using UCEMS.Core.Services.Interfaces;
using UCEMS.Tests.Infrastructure;

namespace UCEMS.Tests;

/// <summary>
/// T09: the case-study race for the last CS-210 seat. Uses its own database so the seeded 1-seat batch is untouched by other tests.
/// </summary>
public class ConcurrencyTests(UcemsAppFactory app) : IClassFixture<UcemsAppFactory>
{
    [Fact(DisplayName = "T09 CS-210 last seat: two simultaneous submissions give exactly 1 Confirmed and 1 Rejected")]
    public async Task T09_LastSeatRace()
    {
        var cs210 = await TestData.GetCs210BatchAsync(app);
        Assert.Equal(1, cs210.MaxCapacity - cs210.EnrolledCount);

        var studentA = await TestData.CreateStudentAsync(app, completedCourseCodes: "CS-101");
        var studentB = await TestData.CreateStudentAsync(app, completedCourseCodes: "CS-101");
        var submissionA = await TestData.InsertSubmittedRequestAsync(app, studentA.Id, cs210.BatchId);
        var submissionB = await TestData.InsertSubmittedRequestAsync(app, studentB.Id, cs210.BatchId);

        // Each delivery runs in its own DI scope (own DbContext and connection), like two Function invocations.
        var results = await Task.WhenAll(new[] { submissionA, submissionB }.Select(id => Task.Run(async () =>
        {
            using var scope = app.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IEnrollmentReviewService>().ProcessSubmissionAsync(id);
        })));

        Assert.All(results, r => Assert.True(r.Succeeded, r.Message));
        Assert.Single(results, r => r.Data == EnrollmentStatus.Confirmed);
        Assert.Single(results, r => r.Data == EnrollmentStatus.Rejected);

        var statuses = new[]
        {
            await TestData.GetEnrollmentAsync(app, submissionA),
            await TestData.GetEnrollmentAsync(app, submissionB)
        };
        var loser = Assert.Single(statuses, r => r.Status == EnrollmentStatus.Rejected);
        Assert.Contains("capacity full", loser.DecisionReason);
        Assert.Equal(1, await TestData.GetEnrolledCountAsync(app, cs210.BatchId));
    }
}
