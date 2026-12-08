using Moq;
using UCEMS.Core.DTOs;
using UCEMS.Core.Services.Dispatchers;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Tests.UnitTests;

/// <summary>
/// The local and Azure dispatchers with Blob Storage and the review service mocked.
/// </summary>
public class DispatcherMoqTests
{
    private static readonly EnrollmentSubmissionBlobDto Payload = new() { SubmissionIdentifier = Guid.NewGuid(), EnrollmentId = 7, StudentId = "s1", BatchId = 3 };

    [Fact(DisplayName = "Moq: local dispatcher saves the JSON, then processes that submission immediately")]
    public async Task Local_UploadsThenProcesses()
    {
        var blob = new Mock<IBlobStorageService>(MockBehavior.Strict);
        var review = new Mock<IEnrollmentReviewService>(MockBehavior.Strict);
        var sequence = new MockSequence();
        blob.InSequence(sequence).Setup(b => b.UploadSubmissionJsonAsync(Payload, It.IsAny<CancellationToken>())).ReturnsAsync("local/request.json");
        review.InSequence(sequence).Setup(r => r.ProcessSubmissionAsync(Payload.SubmissionIdentifier, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<string>.Ok("Confirmed", "Confirmed automatically."));

        var result = await new LocalImmediateEnrollmentDispatcher(blob.Object, review.Object).DispatchAsync(Payload);

        Assert.Equal("local/request.json", result.Data);
        review.Verify(r => r.ProcessSubmissionAsync(Payload.SubmissionIdentifier, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Moq: Azure dispatcher only uploads the JSON; Event Grid triggers processing")]
    public async Task Azure_OnlyUploads()
    {
        var blob = new Mock<IBlobStorageService>();
        blob.Setup(b => b.UploadSubmissionJsonAsync(Payload, It.IsAny<CancellationToken>())).ReturnsAsync("enrollment-requests/request.json");

        var result = await new AzureBlobEnrollmentDispatcher(blob.Object).DispatchAsync(Payload);

        Assert.True(result.Succeeded);
        Assert.Equal("enrollment-requests/request.json", result.Data);
        blob.Verify(b => b.UploadSubmissionJsonAsync(Payload, It.IsAny<CancellationToken>()), Times.Once);
        blob.VerifyNoOtherCalls();
    }
}
