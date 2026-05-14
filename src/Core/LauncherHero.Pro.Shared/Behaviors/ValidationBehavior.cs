using System.Collections.Concurrent;
using System.Reflection;
using FluentValidation;
using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Shared.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly ConcurrentDictionary<Type, MethodInfo> FailureMethodCache = new();

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var results = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .Select(f => new ValidationFailureDetail(f.PropertyName, f.ErrorMessage))
            .ToList();

        if (failures.Count == 0)
            return await next();

        return CreateFailureResult<TResponse>(new ValidationError(failures));
    }

    private static TResult CreateFailureResult<TResult>(ValidationError error)
    {
        var responseType = typeof(TResult);

        if (!responseType.IsGenericType || responseType.GetGenericTypeDefinition() != typeof(Result<>))
            throw new InvalidOperationException(
                $"ValidationBehavior requires TResponse to be Result<T>. Got: {responseType.Name}");

        var method = FailureMethodCache.GetOrAdd(responseType, type =>
        {
            var valueType = type.GetGenericArguments()[0];
            return typeof(Result)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(m => m.Name == nameof(Result.Failure) && m.IsGenericMethod)
                .MakeGenericMethod(valueType);
        });

        return (TResult)method.Invoke(null, [error])!;
    }
}
