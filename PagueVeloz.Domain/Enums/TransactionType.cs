namespace PagueVeloz.Domain.Enums;

/// <summary>
/// Tipos de operações financeiras suportadas pela plataforma.
/// </summary>
public enum TransactionType
{
    Credit = 1,
    Debit = 2,
    Reserve = 3,
    Capture = 4,
    Reversal = 5,
    Transfer = 6
}
