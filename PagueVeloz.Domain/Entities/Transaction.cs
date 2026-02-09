using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Enums;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.Domain.Entities;

/// <summary>
/// Entidade que representa uma transação financeira.
/// Suporta idempotência via IdempotencyKey e rastreabilidade completa.
/// </summary>
public class Transaction : Entity
{
    public Guid AccountId { get; private set; }
    public TransactionType Type { get; private set; }
    public decimal Amount { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public TransactionStatus Status { get; private set; }
    public Guid IdempotencyKey { get; private set; }
    public Guid? OriginalTransactionId { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? FailureReason { get; private set; }

    private Transaction() { }

    private Transaction(
        Guid accountId,
        TransactionType type,
        decimal amount,
        string description,
        Guid idempotencyKey,
        Guid? originalTransactionId = null) : base()
    {
        AccountId = accountId;
        Type = type;
        Amount = amount;
        Description = description;
        Status = TransactionStatus.Pending;
        IdempotencyKey = idempotencyKey;
        OriginalTransactionId = originalTransactionId;
    }

    internal static Transaction Create(
        Guid accountId,
        TransactionType type,
        decimal amount,
        string description,
        Guid idempotencyKey,
        Guid? originalTransactionId = null)
    {
        if (amount <= 0)
            throw new DomainException("Valor da transação deve ser maior que zero.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Descrição da transação não pode ser vazia.");

        return new Transaction(accountId, type, amount, description, idempotencyKey, originalTransactionId);
    }

    internal void Complete()
    {
        if (Status != TransactionStatus.Pending && Status != TransactionStatus.Processing)
            throw new DomainException($"Transação no status '{Status}' não pode ser completada.");

        Status = TransactionStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        SetUpdatedAt();
    }

    internal void Fail(string reason)
    {
        if (Status == TransactionStatus.Completed || Status == TransactionStatus.Reversed)
            throw new DomainException($"Transação no status '{Status}' não pode ser marcada como falha.");

        Status = TransactionStatus.Failed;
        FailureReason = reason;
        SetUpdatedAt();
    }

    internal void MarkAsReversed()
    {
        if (Status != TransactionStatus.Completed)
            throw new DomainException("Somente transações completadas podem ser marcadas como estornadas.");

        Status = TransactionStatus.Reversed;
        SetUpdatedAt();
    }

    internal void MarkAsProcessing()
    {
        if (Status != TransactionStatus.Pending)
            throw new DomainException("Somente transações pendentes podem entrar em processamento.");

        Status = TransactionStatus.Processing;
        SetUpdatedAt();
    }
}
