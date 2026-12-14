using FluentValidation;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Validators;

internal static class ValidationExtensions
{
    public static async Task<Result> ValidateToResultAsync<T>(
        this IValidator<T> validator,
        T instance,
        CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (result.IsValid)
        {
            return Result.Success();
        }

        var first = result.Errors[0];
        var code = string.IsNullOrWhiteSpace(first.ErrorCode) ? "Validation.Failed" : first.ErrorCode;
        return Error.Validation(code, first.ErrorMessage);
    }
}
