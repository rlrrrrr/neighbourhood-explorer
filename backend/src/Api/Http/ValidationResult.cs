namespace NeighbourhoodExplorer.Api.Http;

public sealed record ValidationResult<T>(T? Value, string? ErrorCode, string? ErrorDetail)
{
    public bool IsValid => ErrorCode is null;

    public static ValidationResult<T> Valid(T? value) => new(value, null, null);

    public static ValidationResult<T> Invalid(string code, string detail) => new(default, code, detail);
}
