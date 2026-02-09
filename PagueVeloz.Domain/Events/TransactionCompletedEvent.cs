using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Enums;

namespace PagueVeloz.Domain.Events;

public sealed class TransactionCompletedEvent : DomainEvent
{
    public Guid TransactionId { get; }
    public Guid AccountId { get; }
    public TransactionType TransactionType { get; }
    public decimal Amount { get; }

    public TransactionCompletedEvent(
        Guid transactionId, Guid accountId, TransactionType transactionType, decimal amount)
    {
        TransactionId = transactionId;
        AccountId = accountId;
        TransactionType = transactionType;
        Amount = amount;
    }
}
