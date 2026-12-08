using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace UCEMS.Core.Entities;

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    // Nullable because AcademicAdmin accounts do not have a roll number
    [MaxLength(50)]
    public string? StudentRollNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<StudentCompletedCourse> CompletedCourses { get; set; } = new List<StudentCompletedCourse>();
    public ICollection<EnrollmentRequest> EnrollmentRequests { get; set; } = new List<EnrollmentRequest>();
}