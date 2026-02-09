using PagueVeloz.Domain.Common;

namespace PagueVeloz.Domain.Events;

public sealed class TransferCompletedEvent : DomainEvent
{
    public Guid SourceAccountId { get; }
    public Guid DestinationAccountId { get; }
    public decimal Amount { get; }
    public Guid DebitTransactionId { get; }
    public Guid CreditTransactionId { get; }

    public TransferCompletedEvent(
        Guid sourceAccountId,
        Guid destinationAccountId,
        decimal amount,
        Guid debitTransactionId,
        Guid creditTransactionId)
    {
        SourceAccountId = sourceAccountId;
        DestinationAccountId = destinationAccountId;
        Amount = amount;
        DebitTransactionId = debitTransactionId;
        CreditTransactionId = creditTransactionId;
    }
}
