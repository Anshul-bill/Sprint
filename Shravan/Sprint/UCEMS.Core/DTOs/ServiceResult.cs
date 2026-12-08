namespace UCEMS.Core.DTOs;

public class ServiceResult
{
    public bool Succeeded { get; set; }
    public string Message { get; set; } = string.Empty;

    public static ServiceResult Ok(string message = "Success") =>
        new() { Succeeded = true, Message = message };

    public static ServiceResult Fail(string message) =>
        new() { Succeeded = false, Message = message };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; set; }

    public static ServiceResult<T> Ok(T data, string message = "Success") =>
        new() { Succeeded = true, Data = data, Message = message };

    public new static ServiceResult<T> Fail(string message) =>
        new() { Succeeded = false, Message = message };
}