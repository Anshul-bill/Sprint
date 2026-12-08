using System.ComponentModel.DataAnnotations;

namespace UCEMS.Web.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class EnrollmentDraftViewModel
{
    public int? EnrollmentId { get; set; }

    [Required]
    public int BatchId { get; set; }

    public IFormFile? EvidenceFile { get; set; }
}

public class EnrollmentDecisionViewModel
{
    [Required]
    public int EnrollmentId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}