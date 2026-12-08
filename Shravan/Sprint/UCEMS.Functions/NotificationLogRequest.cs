namespace UCEMS.Functions;

/// <summary>
/// Body sent by the Logic App to <see cref="EnrollmentFunctions.LogNotification"/> after it tries to email the student.
/// </summary>
/// <param name="EnrollmentId">Enrollment the email was about.</param>
/// <param name="RecipientEmail">Address the email was sent to.</param>
/// <param name="Subject">Email subject line.</param>
/// <param name="DeliveryStatus">Result reported by the email connector, e.g. <c>Sent</c> or <c>Failed</c>.</param>
public record NotificationLogRequest(int EnrollmentId, string RecipientEmail, string Subject, string DeliveryStatus);
