using System.Text.RegularExpressions;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.Domain.ValueObjects;

/// <summary>
/// Value Object que representa um CPF válido.
/// Encapsula validação completa com dígitos verificadores.
/// </summary>
public partial class Cpf : ValueObject
{
    public string Value { get; }

    private Cpf() { Value = string.Empty; }

    private Cpf(string value)
    {
        Value = value;
    }

    public static Cpf Create(string cpf)
    {
        var cleaned = CleanCpfRegex().Replace(cpf ?? string.Empty, "");

        if (string.IsNullOrWhiteSpace(cleaned))
            throw new DomainException("CPF não pode ser vazio.");

        if (cleaned.Length != 11)
            throw new DomainException("CPF deve conter 11 dígitos.");

        if (cleaned.Distinct().Count() == 1)
            throw new DomainException("CPF inválido.");

        if (!IsValid(cleaned))
            throw new DomainException("CPF inválido.");

        return new Cpf(cleaned);
    }

    private static bool IsValid(string cpf)
    {
        var digits = cpf.Select(c => int.Parse(c.ToString())).ToArray();

        var sum1 = 0;
        for (var i = 0; i < 9; i++)
            sum1 += digits[i] * (10 - i);

        var remainder1 = sum1 % 11;
        var digit1 = remainder1 < 2 ? 0 : 11 - remainder1;

        if (digits[9] != digit1)
            return false;

        var sum2 = 0;
        for (var i = 0; i < 10; i++)
            sum2 += digits[i] * (11 - i);

        var remainder2 = sum2 % 11;
        var digit2 = remainder2 < 2 ? 0 : 11 - remainder2;

        return digits[10] == digit2;
    }

    public string Formatted => $"{Value[..3]}.{Value[3..6]}.{Value[6..9]}-{Value[9..]}";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Formatted;

    [GeneratedRegex(@"[^\d]")]
    private static partial Regex CleanCpfRegex();
}
