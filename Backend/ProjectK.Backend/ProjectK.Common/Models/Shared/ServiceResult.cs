using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Models.Shared;

/// <summary>
/// The one answer of every request. A handler returns the data itself for a plain success
/// (<c>return dto;</c>, <c>return Unit.Value;</c>) and a <see cref="ServiceResult.Failure"/> for a failure
/// (<c>return ServiceResult.NotFound(KurinErrors.MemberNotFound, "No such member.");</c>); both turn
/// into this type on the way out.
/// </summary>
public record ServiceResult<T>(
    ResultType Type,
    T? Data = default,
    string? CreatedAtActionName = null,
    object? CreatedAtRouteValues = null)
{
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static implicit operator ServiceResult<T>(T data) => new(ResultType.Success, data);

    public static implicit operator ServiceResult<T>(ServiceResult.Failure failure) =>
        ServiceResult.Failed<T>(failure.Type, failure.ErrorCode, failure.ErrorMessage);
}

/// <summary>Failures by kind, with the code from the module's <c>&lt;M&gt;Errors</c> catalogue.</summary>
public static class ServiceResult
{
    /// <summary>A failure before it knows which result it answers; it becomes any <see cref="ServiceResult{T}"/>.</summary>
    public sealed record Failure(ResultType Type, string ErrorCode, string ErrorMessage);

    /// <summary>A failure already typed as the result it answers, for where no conversion picks the type.</summary>
    public static ServiceResult<T> Failed<T>(ResultType type, string errorCode, string errorMessage) =>
        new(type) { ErrorCode = errorCode, ErrorMessage = errorMessage };

    public static Failure NotFound(string errorCode, string errorMessage) => new(ResultType.NotFound, errorCode, errorMessage);

    public static Failure BadRequest(string errorCode, string errorMessage) => new(ResultType.BadRequest, errorCode, errorMessage);

    public static Failure Unauthorized(string errorCode, string errorMessage) => new(ResultType.Unauthorized, errorCode, errorMessage);

    public static Failure Forbidden(string errorCode, string errorMessage) => new(ResultType.Forbidden, errorCode, errorMessage);

    public static Failure Conflict(string errorCode, string errorMessage) => new(ResultType.Conflict, errorCode, errorMessage);

    public static Failure InternalServerError(string errorCode, string errorMessage) =>
        new(ResultType.InternalServerError, errorCode, errorMessage);

    public static Failure UnprocessableEntity(string errorCode, string errorMessage) =>
        new(ResultType.UnprocessableEntity, errorCode, errorMessage);

    public static Failure TooManyRequests(string errorCode, string errorMessage) => new(ResultType.TooManyRequests, errorCode, errorMessage);
}
