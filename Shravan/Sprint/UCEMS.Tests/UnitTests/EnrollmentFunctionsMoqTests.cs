using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UCEMS.Core.Constants;
using UCEMS.Core.DTOs;
using UCEMS.Core.Services.Interfaces;
using UCEMS.Functions;

namespace UCEMS.Tests.UnitTests;

/// <summary>
/// The Azure Function endpoints with the review service mocked and a private in-memory database.
/// </summary>
public sealed class EnrollmentFunctionsMoqTests : IDisposable
{
    private readonly UnitTestDb _db = new();
    private readonly Mock<IEnrollmentReviewService> _review = new();

    private EnrollmentFunctions CreateFunctions() => new(_review.Object, _db.Context, NullLogger<EnrollmentFunctions>.Instance);

    private static HttpRequest JsonRequest(string body, string contentType = "application/json")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.ContentType = contentType;
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        return context.Request;
    }

    private static JsonElement Body(IActionResult result) =>
        JsonSerializer.SerializeToElement(Assert.IsAssignableFrom<ObjectResult>(result).Value);

    private static int? StatusOf(IActionResult result) => Assert.IsAssignableFrom<ObjectResult>(result).StatusCode;

    // ---------- ProcessEnrollment ----------

    [Theory(DisplayName = "Moq T10: ProcessEnrollment returns 400 for malformed JSON and never processes")]
    [InlineData("{ not json", "application/json")]
    [InlineData("{\"SubmissionIdentifier\":\"not-a-guid\"}", "application/json")]
    [InlineData("hello", "text/plain")]
    public async Task Process_MalformedJson_BadRequest(string body, string contentType)
    {
        var result = await CreateFunctions().ProcessEnrollment(JsonRequest(body, contentType), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Malformed request JSON.", Body(result).GetProperty("reason").GetString());
        _review.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "Moq T10: ProcessEnrollment returns 400 when SubmissionIdentifier is missing")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("{\"SubmissionIdentifier\":\"00000000-0000-0000-0000-000000000000\"}")]
    public async Task Process_MissingId_BadRequest(string body)
    {
        var result = await CreateFunctions().ProcessEnrollment(JsonRequest(body), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("SubmissionIdentifier is missing.", Body(result).GetProperty("reason").GetString());
        _review.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "Moq: ProcessEnrollment returns 404 for an unknown submission")]
    public async Task Process_UnknownId_NotFound()
    {
        _review.Setup(r => r.ProcessSubmissionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<string>.Fail("Submission identifier not found."));

        var result = await CreateFunctions().ProcessEnrollment(JsonRequest($"{{\"SubmissionIdentifier\":\"{Guid.NewGuid()}\"}}"), CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact(DisplayName = "Moq: first processing returns 200 with the outcome and shouldNotify = true")]
    public async Task Process_FirstDelivery_Notifies()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Submitted);
        _review.Setup(r => r.ProcessSubmissionAsync(request.SubmissionIdentifier, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<string>.Ok(EnrollmentStatus.Confirmed, "Confirmed automatically."));

        // Logic App sends the blob JSON as written by the web app (PascalCase).
        var json = JsonSerializer.Serialize(new EnrollmentSubmissionBlobDto { SubmissionIdentifier = request.SubmissionIdentifier, EnrollmentId = request.EnrollmentId });
        var result = await CreateFunctions().ProcessEnrollment(JsonRequest(json), CancellationToken.None);

        var body = Body(Assert.IsType<OkObjectResult>(result));
        Assert.Equal(EnrollmentStatus.Confirmed, body.GetProperty("status").GetString());
        Assert.Equal("student@test.edu", body.GetProperty("studentEmail").GetString());
        Assert.Equal("UT-100", body.GetProperty("course").GetString());
        Assert.True(body.GetProperty("shouldNotify").GetBoolean());
        _review.Verify(r => r.ProcessSubmissionAsync(request.SubmissionIdentifier, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Moq T10: duplicate Event Grid delivery returns 200 with shouldNotify = false (no second email)")]
    public async Task Process_DuplicateDelivery_DoesNotNotify()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Confirmed);
        _review.Setup(r => r.ProcessSubmissionAsync(request.SubmissionIdentifier, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<string>.Ok(EnrollmentStatus.Confirmed, "Already processed (idempotent skip)."));

        var result = await CreateFunctions().ProcessEnrollment(JsonRequest($"{{\"submissionIdentifier\":\"{request.SubmissionIdentifier}\"}}"), CancellationToken.None);

        Assert.False(Body(Assert.IsType<OkObjectResult>(result)).GetProperty("shouldNotify").GetBoolean());
    }

    [Fact(DisplayName = "Moq: processing failure on an existing submission returns 503 so the Logic App retries")]
    public async Task Process_Failure_ServiceUnavailable()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Submitted);
        _review.Setup(r => r.ProcessSubmissionAsync(request.SubmissionIdentifier, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<string>.Fail("High concurrency conflict. Please retry."));

        var result = await CreateFunctions().ProcessEnrollment(JsonRequest($"{{\"SubmissionIdentifier\":\"{request.SubmissionIdentifier}\"}}"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, StatusOf(result));
    }

    // ---------- LogNotification ----------

    [Fact(DisplayName = "Moq: LogNotification saves the email attempt and returns its id")]
    public async Task Log_Valid_Saved()
    {
        var request = await _db.SeedRequestAsync(EnrollmentStatus.Confirmed);
        var json = JsonSerializer.Serialize(new NotificationLogRequest(request.EnrollmentId, "student@test.edu", "Enrollment Confirmed: UT-100", "Sent"));

        var result = await CreateFunctions().LogNotification(JsonRequest(json), CancellationToken.None);

        var id = Body(Assert.IsType<OkObjectResult>(result)).GetProperty("notificationId").GetInt32();
        var saved = await _db.Context.NotificationLogs.AsNoTracking().SingleAsync(n => n.NotificationId == id);
        Assert.Equal(request.EnrollmentId, saved.EnrollmentId);
        Assert.Equal("Sent", saved.DeliveryStatus);
        _review.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "Moq: LogNotification returns 400 for malformed JSON or missing fields")]
    [InlineData("{ not json")]
    [InlineData("{}")]
    [InlineData("{\"EnrollmentId\":1,\"RecipientEmail\":\"a@b.c\",\"Subject\":\" \",\"DeliveryStatus\":\"Sent\"}")]
    public async Task Log_Invalid_BadRequest(string body)
    {
        var result = await CreateFunctions().LogNotification(JsonRequest(body), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(0, await _db.Context.NotificationLogs.CountAsync());
    }

    [Fact(DisplayName = "Moq: LogNotification returns 404 for an unknown enrollment")]
    public async Task Log_UnknownEnrollment_NotFound()
    {
        var json = JsonSerializer.Serialize(new NotificationLogRequest(9999, "student@test.edu", "Subject", "Sent"));

        var result = await CreateFunctions().LogNotification(JsonRequest(json), CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    public void Dispose() => _db.Dispose();
}
