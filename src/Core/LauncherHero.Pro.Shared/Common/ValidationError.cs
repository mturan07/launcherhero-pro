namespace LauncherHero.Pro.Shared.Common;

public sealed record ValidationError : Error
{
    public ValidationError(IReadOnlyList<ValidationFailureDetail> errors)
        : base("Validation.Failed", "One or more validation failures occurred.", ErrorType.Validation)
    {
        Errors = errors;
    }

    public IReadOnlyList<ValidationFailureDetail> Errors { get; init; }
}

public sealed record ValidationFailureDetail(string PropertyName, string ErrorMessage);
