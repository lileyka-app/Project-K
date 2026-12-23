using System.Reflection;
using FluentValidation;

namespace ProjectK.BusinessLogic.Behaviors;

/// <summary>
/// Runs every <see cref="IValidator{T}"/> registered for the request before the handler.
/// On failure it short-circuits with a <see cref="ServiceResult{T}"/> of
/// <see cref="ResultType.BadRequest"/> — so validation errors flow through the same
/// result-to-HTTP mapping as the rest of the app instead of surfacing as exceptions.
/// A request with no registered validator passes straight through.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const string ValidationErrorCode = "ValidationFailed";

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);

        // Run all validators for this request type in parallel, then collect every failure.
        var results = await Task.WhenAll(
            validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

        var failures = results
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await next(cancellationToken);
        }

        var message = string.Join("; ", failures.Select(failure => failure.ErrorMessage));

        // TResponse is ServiceResult<TData>, but TData is only known at runtime here, so we
        // build the failure through the static ServiceResult<TData>.Failure factory via reflection.
        if (TryBuildServiceResultFailure(message, out var failureResponse))
        {
            return failureResponse;
        }

        // Fallback for the rare request whose response is not a ServiceResult<T>.
        throw new ValidationException(failures);
    }

    private static bool TryBuildServiceResultFailure(string message, out TResponse response)
    {
        response = default!;

        var responseType = typeof(TResponse);
        if (!responseType.IsGenericType ||
            responseType.GetGenericTypeDefinition() != typeof(ServiceResult<>))
        {
            return false;
        }

        var failureMethod = typeof(ServiceResult)
            .GetMethod(nameof(ServiceResult.Failed), BindingFlags.Public | BindingFlags.Static)?
            .MakeGenericMethod(responseType.GetGenericArguments()[0]);

        if (failureMethod is null)
        {
            return false;
        }

        response = (TResponse)failureMethod.Invoke(
            null,
            [ResultType.BadRequest, ValidationErrorCode, message])!;
        return true;
    }
}
