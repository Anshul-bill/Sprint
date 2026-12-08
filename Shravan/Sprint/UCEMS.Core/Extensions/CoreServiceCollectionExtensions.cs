using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UCEMS.Core.Data;
using UCEMS.Core.Services;
using UCEMS.Core.Services.Dispatchers;
using UCEMS.Core.Services.Interfaces;

namespace UCEMS.Core.Extensions;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddUcemsCore(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("DefaultConnection")));

        // Core domain services (Scoped per request / per Function invocation)
        services.AddScoped<IAcademicTermService, AcademicTermService>();
        services.AddScoped<ICourseCatalogService, CourseCatalogService>();
        services.AddScoped<IEnrollmentEligibilityService, EnrollmentEligibilityService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<IEnrollmentReviewService, EnrollmentReviewService>();
        services.AddScoped<IReportingService, ReportingService>();

        // Automatically switches between Local and Azure based on Blob:ServiceUri!
        // NOTE: Until you add AzureBlobStorageService.cs (Day 4 Azure Guide), both branches can use LocalStubBlobStorageService.
        var useAzureBlob = !string.IsNullOrWhiteSpace(config["Blob:ServiceUri"]);
        if (useAzureBlob)
        {
           // services.AddScoped<IBlobStorageService, AzureBlobStorageService>(); // Swap from LocalStub once AzureBlobStorageService is added
            services.AddScoped<IEnrollmentDispatcher, AzureBlobEnrollmentDispatcher>();
        }
        else
        {
            services.AddScoped<IBlobStorageService, LocalStubBlobStorageService>();
            services.AddScoped<IEnrollmentDispatcher, LocalImmediateEnrollmentDispatcher>();
        }

        return services;
    }
}