using System.ComponentModel.DataAnnotations;

namespace UCEMS.Core.Entities;

public class Course
{
    [Key]
    public int CourseId { get; set; }

    [Required, MaxLength(20)]
    public string CourseCode { get; set; } = string.Empty; // e.g., CS-210

    [Required, MaxLength(200)]
    public string CourseTitle { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public int Credits { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CoursePrerequisite> Prerequisites { get; set; } = new List<CoursePrerequisite>();
    public ICollection<CoursePrerequisite> RequiredForCourses { get; set; } = new List<CoursePrerequisite>();
    public ICollection<CourseBatch> CourseBatches { get; set; } = new List<CourseBatch>();
}