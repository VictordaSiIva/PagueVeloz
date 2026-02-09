using PagueVeloz.Domain.Common;

namespace PagueVeloz.Domain.Events;

public sealed class TransactionReversedEvent : DomainEvent
{
    public Guid ReversalTransactionId { get; }
    public Guid OriginalTransactionId { get; }
    public Guid AccountId { get; }
    public decimal Amount { get; }

    public TransactionReversedEvent(
        Guid reversalTransactionId, Guid originalTransactionId, Guid accountId, decimal amount)
    {
        ReversalTransactionId = reversalTransactionId;
        OriginalTransactionId = originalTransactionId;
        AccountId = accountId;
        Amount = amount;
    }
}
