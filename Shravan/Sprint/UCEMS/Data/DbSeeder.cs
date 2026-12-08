using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Constants;
using UCEMS.Core.Data;
using UCEMS.Core.Entities;

namespace UCEMS.Web.Data;

public static class DbSeeder
{
    /// <summary>
    /// Seeds roles, the first Academic Admin and, if no terms exist, the sample term with the CS-101 / CS-210 scenario.
    /// Safe to run on every startup; existing data is not duplicated.
    /// </summary>
    /// <param name="services">Root service provider; a scope is created internally.</param>
    /// <param name="config">Configuration providing <c>SeedAdmin:Email</c> and <c>SeedAdmin:Password</c>. The admin is skipped if no password is set.</param>
    /// <exception cref="InvalidOperationException">if <see cref="ApplicationDbContext"/> or Identity services are not registered.</exception>
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Seed Roles
        foreach (var role in new[] { AppRoles.AcademicAdmin, AppRoles.Student })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2. Seed Initial Admin (read from User Secrets / Azure App Settings)
        var adminEmail = config["SeedAdmin:Email"] ?? "admin@university.edu";
        var adminPassword = config["SeedAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(adminPassword) && await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Academic Admin",
                StudentRollNumber = null, // Filtered unique index allows multiple NULL admins
                IsActive = true
            };
            var res = await userManager.CreateAsync(admin, adminPassword);
            if (res.Succeeded) await userManager.AddToRoleAsync(admin, AppRoles.AcademicAdmin);
        }

        // 3. Seed Sample Term & CS-210 Scenario (only if empty)
        if (!await db.AcademicTerms.AnyAsync())
        {
            var term = new AcademicTerm
            {
                TermName = "Spring 2026",
                RegistrationStartDate = DateTime.UtcNow.AddDays(-5),
                RegistrationEndDate = DateTime.UtcNow.AddDays(30),
                WithdrawalDeadline = DateTime.UtcNow.AddDays(45),
                IsActive = true
            };
            db.AcademicTerms.Add(term);

            var cs101 = new Course { CourseCode = "CS-101", CourseTitle = "Intro to Computer Science", Credits = 3, IsActive = true };
            var cs210 = new Course { CourseCode = "CS-210", CourseTitle = "Cloud Architecture", Credits = 4, IsActive = true };
            db.Courses.AddRange(cs101, cs210);
            await db.SaveChangesAsync();

            db.CoursePrerequisites.Add(new CoursePrerequisite { CourseId = cs210.CourseId, RequiredCourseId = cs101.CourseId });

            var batch = new CourseBatch
            {
                CourseId = cs210.CourseId,
                TermId = term.TermId,
                BatchCode = "B-01",
                InstructorName = "Dr. A. Rao",
                MaxCapacity = 1, // 1 seat left — matches Case Study CS-210 test!
                EnrolledCount = 0,
                RequiresManualApproval = false
            };
            db.CourseBatches.Add(batch);
            await db.SaveChangesAsync();

            db.BatchSchedules.Add(new BatchSchedule
            {
                BatchId = batch.BatchId,
                DayOfWeek = 1, // Monday
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(11, 30, 0),
                RoomNumber = "CS-204"
            });
            await db.SaveChangesAsync();
        }
    }
}