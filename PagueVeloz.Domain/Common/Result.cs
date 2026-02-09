namespace PagueVeloz.Domain.Common;

/// <summary>
/// Implementação do padrão Result para tratamento funcional de erros,
/// evitando exceções para fluxos de negócio esperados.
/// </summary>
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; }

    protected Result(bool isSuccess, string error)
    {
        if (isSuccess && !string.IsNullOrEmpty(error))
            throw new InvalidOperationException("Um resultado de sucesso não pode conter uma mensagem de erro.");

        if (!isSuccess && string.IsNullOrEmpty(error))
            throw new InvalidOperationException("Um resultado de falha deve conter uma mensagem de erro.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, string.Empty);
    public static Result Failure(string error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, string.Empty);
    public static Result<T> Failure<T>(string error) => new(default, false, error);
}

/// <summary>
/// Result genérico que encapsula um valor de retorno tipado.
/// </summary>
public class Result<T> : Result
{
    public T? Value { get; }

    protected internal Result(T? value, bool isSuccess, string error)
        : base(isSuccess, error)
    {
        Value = value;
    }

    public static implicit operator Result<T>(T value) => Success(value);
}
