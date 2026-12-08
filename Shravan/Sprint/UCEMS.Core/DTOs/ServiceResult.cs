namespace UCEMS.Core.DTOs;

/// <summary>
/// Outcome of a service operation. Business-rule failures are returned here instead of thrown,
/// so controllers can show <see cref="Message"/> to the user.
/// </summary>
public class ServiceResult
{
    public bool Succeeded { get; set; }
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="message">Message shown to the user.</param>
    public static ServiceResult Ok(string message = "Success") =>
        new() { Succeeded = true, Message = message };

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="message">Reason shown to the user.</param>
    public static ServiceResult Fail(string message) =>
        new() { Succeeded = false, Message = message };
}

/// <summary>
/// <see cref="ServiceResult"/> that also carries a value on success.
/// </summary>
/// <typeparam name="T">Type of the returned value, e.g. a new record id.</typeparam>
public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; set; }

    /// <summary>
    /// Creates a successful result that carries <paramref name="data"/>.
    /// </summary>
    /// <param name="data">Value returned to the caller, e.g. a new record id.</param>
    /// <param name="message">Message shown to the user.</param>
    public static ServiceResult<T> Ok(T data, string message = "Success") =>
        new() { Succeeded = true, Data = data, Message = message };

    /// <summary>
    /// Creates a failed result with no value.
    /// </summary>
    /// <param name="message">Reason shown to the user.</param>
    public new static ServiceResult<T> Fail(string message) =>
        new() { Succeeded = false, Message = message };
}