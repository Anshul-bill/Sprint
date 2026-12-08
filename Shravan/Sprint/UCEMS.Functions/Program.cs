using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UCEMS.Core.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

// Same DbContext and enrollment rules as the web app. Do not set Blob:ServiceUri on the Function App;
// the Function never uploads blobs, it only processes them.
builder.Services.AddUcemsCore(builder.Configuration);

builder.Build().Run();
