namespace PagueVeloz.Domain.Enums;

/// <summary>
/// Status do ciclo de vida de uma transação financeira.
/// </summary>
public enum TransactionStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4,
    Reversed = 5,
    Cancelled = 6
}
