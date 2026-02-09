using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.Domain.ValueObjects;

/// <summary>
/// Value Object que representa um valor monetário com precisão decimal.
/// Encapsula regras de validação e operações aritméticas seguras.
/// </summary>
public class Money : ValueObject
{
    public decimal Amount { get; }

    private Money() { }

    private Money(decimal amount)
    {
        Amount = Math.Round(amount, 2, MidpointRounding.ToEven);
    }

    public static Money Create(decimal amount)
    {
        if (amount < 0)
            throw new DomainException("O valor monetário não pode ser negativo.");

        return new Money(amount);
    }

    public static Money Zero => new(0);

    /// <summary>
    /// Cria um Money permitindo valores negativos (usado quando o limite de crédito cobre o saldo).
    /// </summary>
    public static Money CreateAllowNegative(decimal amount) => new(amount);

    public Money Add(Money other) => new(Amount + other.Amount);

    public Money Subtract(Money other)
    {
        var result = Amount - other.Amount;
        if (result < 0)
            throw new DomainException("Operação resultaria em valor monetário negativo.");

        return new Money(result);
    }

    public bool IsGreaterThan(Money other) => Amount > other.Amount;
    public bool IsGreaterThanOrEqual(Money other) => Amount >= other.Amount;
    public bool IsLessThan(Money other) => Amount < other.Amount;
    public bool IsZero() => Amount == 0;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
    }

    public override string ToString() => $"R$ {Amount:N2}";

    public static Money operator +(Money left, Money right) => left.Add(right);

    public static Money operator -(Money left, Money right) => left.Subtract(right);

    public static bool operator >(Money left, Money right) => left.IsGreaterThan(right);

    public static bool operator <(Money left, Money right) => left.IsLessThan(right);

    public static bool operator >=(Money left, Money right) => left.IsGreaterThanOrEqual(right);

    public static bool operator <=(Money left, Money right) => !left.IsGreaterThan(right);
}
