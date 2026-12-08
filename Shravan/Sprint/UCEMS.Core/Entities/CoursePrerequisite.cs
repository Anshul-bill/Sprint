namespace UCEMS.Core.Entities;

// Self-referencing many-to-many junction table (composite PK configured in DbContext)
public class CoursePrerequisite
{
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int RequiredCourseId { get; set; }
    public Course RequiredCourse { get; set; } = null!;
}