using System.ComponentModel.DataAnnotations;

namespace UCEMS.Core.Entities;

public class AcademicTerm
{
    [Key]
    public int TermId { get; set; }

    [Required, MaxLength(100)]
    public string TermName { get; set; } = string.Empty;

    public DateTime RegistrationStartDate { get; set; }
    public DateTime RegistrationEndDate { get; set; }
    public DateTime WithdrawalDeadline { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CourseBatch> CourseBatches { get; set; } = new List<CourseBatch>();
}