using System.ComponentModel.DataAnnotations;

namespace UCEMS.Core.Entities;

public class StudentCompletedCourse
{
    [Key]
    public int CompletionId { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;
    public ApplicationUser Student { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    [Required, MaxLength(5)]
    public string Grade { get; set; } = string.Empty;

    public DateOnly CompletedDate { get; set; }
}