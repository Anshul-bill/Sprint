using System.Net;

namespace UCEMS.Tests;

/// <summary>
/// T12 (Azure part): anonymous calls to the deployed Blob container and Function must be refused.
/// Skipped unless the URLs are provided, e.g.
/// <c>$env:UCEMS_TEST_BLOB_URL="https://&lt;account&gt;.blob.core.windows.net/enrollment-requests/&lt;id&gt;.json"</c> and
/// <c>$env:UCEMS_TEST_FUNCTION_URL="https://&lt;func&gt;.azurewebsites.net/api/enrollments/process"</c> (without the key).
/// </summary>
public class AzureSmokeTests
{
    private static readonly HttpClient Http = new();

    [SkippableFact(DisplayName = "T12c Anonymous read of a private enrollment blob is denied")]
    public async Task T12c_AnonymousBlobReadDenied()
    {
        var url = Environment.GetEnvironmentVariable("UCEMS_TEST_BLOB_URL");
        Skip.If(string.IsNullOrWhiteSpace(url), "Set UCEMS_TEST_BLOB_URL to run against Azure.");

        var response = await Http.GetAsync(url);

        // Private containers answer 404 (ResourceNotFound) or 409 (PublicAccessNotPermitted) to anonymous callers.
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.Conflict, HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
    }

    [SkippableFact(DisplayName = "T12d Calling the Function without its key returns 401")]
    public async Task T12d_FunctionWithoutKeyDenied()
    {
        var url = Environment.GetEnvironmentVariable("UCEMS_TEST_FUNCTION_URL");
        Skip.If(string.IsNullOrWhiteSpace(url), "Set UCEMS_TEST_FUNCTION_URL to run against Azure.");

        var response = await Http.PostAsync(url, new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
