using System.Text.RegularExpressions;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.Domain.ValueObjects;

/// <summary>
/// Value Object que representa um endereço de e-mail válido.
/// </summary>
public partial class Email : ValueObject
{
    public string Value { get; }

    private Email() { Value = string.Empty; }

    private Email(string value)
    {
        Value = value.ToLowerInvariant().Trim();
    }

    public static Email Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("E-mail não pode ser vazio.");

        if (!EmailRegex().IsMatch(email.Trim()))
            throw new DomainException("Formato de e-mail inválido.");

        return new Email(email);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$")]
    private static partial Regex EmailRegex();
}
