using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Data;
using UCEMS.Core.Entities;
using UCEMS.Core.Extensions;
using UCEMS.Core.Services;
using UCEMS.Core.Services.Interfaces;
using UCEMS.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Database (EF Core 9 Code First)
//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddUcemsCore(builder.Configuration);



// 2. ASP.NET Core Identity (Fresher-friendly, secure defaults)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// 3. Cookie Authentication Settings (Section 4.3)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// 4. Register Application Services (Scoped for DB services)
//builder.Services.AddScoped<ICourseCatalogService, CourseCatalogService>();
//builder.Services.AddScoped<IEnrollmentEligibilityService, EnrollmentEligibilityService>();
//builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
//builder.Services.AddScoped<IEnrollmentReviewService, EnrollmentReviewService>();
//builder.Services.AddScoped<IReportingService, ReportingService>();

//// [AZURE HOOK] On Day 4, replace LocalStubBlobStorageService with AzureBlobStorageService!
//builder.Services.AddScoped<IBlobStorageService, LocalStubBlobStorageService>();


builder.Services.AddControllersWithViews();

var app = builder.Build();

// 5. Global Exception Handling -> Common Error Page
//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Home/Error");
//    app.UseHsts();
//}
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

// 6. EXACT Middleware Order: Routing -> Authentication -> Authorization
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

// 7. Seed Roles, Admin & Sample Data
await DbSeeder.SeedAsync(app.Services, app.Configuration);

app.Run();

public partial class Program;