using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Enums;
using PagueVeloz.Domain.Events;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Domain.Entities;

/// <summary>
/// Entidade que representa uma conta financeira.
/// Gerencia saldo disponível, reservado e limite de crédito.
/// Utiliza RowVersion para controle de concorrência otimista.
/// </summary>
public class Account : Entity
{
    private readonly List<Transaction> _transactions = [];

    public Guid ClientId { get; private set; }
    public string AccountNumber { get; private set; } = string.Empty;
    public Money AvailableBalance { get; private set; } = Money.Zero;
    public Money ReservedBalance { get; private set; } = Money.Zero;
    public Money CreditLimit { get; private set; } = Money.Zero;
    public AccountStatus Status { get; private set; }
    public uint RowVersion { get; private set; }
    public IReadOnlyCollection<Transaction> Transactions => _transactions.AsReadOnly();

    private Account() { }

    private Account(Guid clientId, decimal creditLimit) : base()
    {
        ClientId = clientId;
        AccountNumber = GenerateAccountNumber();
        AvailableBalance = Money.Zero;
        ReservedBalance = Money.Zero;
        CreditLimit = Money.Create(creditLimit);
        Status = AccountStatus.Active;
    }

    internal static Account Create(Guid clientId, decimal creditLimit)
    {
        if (creditLimit < 0)
            throw new DomainException("Limite de crédito não pode ser negativo.");

        return new Account(clientId, creditLimit);
    }

    /// <summary>
    /// Retorna o saldo total operacional (disponível + limite de crédito - reservado).
    /// </summary>
    public Money OperationalBalance => AvailableBalance + CreditLimit - ReservedBalance;

    /// <summary>
    /// Aplica um crédito na conta, aumentando o saldo disponível.
    /// </summary>
    public Transaction ApplyCredit(decimal amount, string description, Guid idempotencyKey)
    {
        EnsureAccountIsActive();

        var money = Money.Create(amount);
        if (money.IsZero())
            throw new DomainException("Valor do crédito deve ser maior que zero.");

        AvailableBalance = AvailableBalance.Add(money);
        SetUpdatedAt();

        var transaction = Transaction.Create(
            Id, TransactionType.Credit, amount, description, idempotencyKey);

        transaction.Complete();
        _transactions.Add(transaction);

        AddDomainEvent(new TransactionCompletedEvent(
            transaction.Id, Id, TransactionType.Credit, amount));

        return transaction;
    }

    /// <summary>
    /// Aplica um débito na conta, diminuindo o saldo disponível.
    /// Considera o limite de crédito operacional.
    /// </summary>
    public Transaction ApplyDebit(decimal amount, string description, Guid idempotencyKey)
    {
        EnsureAccountIsActive();

        var money = Money.Create(amount);
        if (money.IsZero())
            throw new DomainException("Valor do débito deve ser maior que zero.");

        if (OperationalBalance < money)
            throw new DomainException(
                $"Saldo operacional insuficiente. Disponível: {OperationalBalance}, Solicitado: {money}");

        // Permite saldo disponível negativo quando coberto pelo limite de crédito
        AvailableBalance = Money.CreateAllowNegative(AvailableBalance.Amount - money.Amount);
        SetUpdatedAt();

        var transaction = Transaction.Create(
            Id, TransactionType.Debit, amount, description, idempotencyKey);

        transaction.Complete();
        _transactions.Add(transaction);

        AddDomainEvent(new TransactionCompletedEvent(
            transaction.Id, Id, TransactionType.Debit, amount));

        return transaction;
    }

    /// <summary>
    /// Reserva um valor do saldo disponível, movendo para saldo reservado.
    /// Utilizado em fluxos de pré-autorização.
    /// </summary>
    public Transaction ApplyReserve(decimal amount, string description, Guid idempotencyKey)
    {
        EnsureAccountIsActive();

        var money = Money.Create(amount);
        if (money.IsZero())
            throw new DomainException("Valor da reserva deve ser maior que zero.");

        if (OperationalBalance < money)
            throw new DomainException(
                $"Saldo operacional insuficiente para reserva. Disponível: {OperationalBalance}, Solicitado: {money}");

        AvailableBalance = Money.CreateAllowNegative(AvailableBalance.Amount - money.Amount);
        ReservedBalance = ReservedBalance.Add(money);
        SetUpdatedAt();

        var transaction = Transaction.Create(
            Id, TransactionType.Reserve, amount, description, idempotencyKey);

        transaction.Complete();
        _transactions.Add(transaction);

        AddDomainEvent(new TransactionCompletedEvent(
            transaction.Id, Id, TransactionType.Reserve, amount));

        return transaction;
    }

    /// <summary>
    /// Captura um valor previamente reservado, efetivando a operação.
    /// O valor é removido do saldo reservado.
    /// </summary>
    public Transaction ApplyCapture(decimal amount, string description, Guid idempotencyKey, Guid originalTransactionId)
    {
        EnsureAccountIsActive();

        var money = Money.Create(amount);
        if (money.IsZero())
            throw new DomainException("Valor da captura deve ser maior que zero.");

        if (ReservedBalance < money)
            throw new DomainException(
                $"Saldo reservado insuficiente para captura. Reservado: {ReservedBalance}, Solicitado: {money}");

        ReservedBalance = Money.CreateAllowNegative(ReservedBalance.Amount - money.Amount);
        SetUpdatedAt();

        var transaction = Transaction.Create(
            Id, TransactionType.Capture, amount, description, idempotencyKey, originalTransactionId);

        transaction.Complete();
        _transactions.Add(transaction);

        AddDomainEvent(new TransactionCompletedEvent(
            transaction.Id, Id, TransactionType.Capture, amount));

        return transaction;
    }

    /// <summary>
    /// Estorna uma transação, revertendo seus efeitos financeiros.
    /// Suporta estorno de crédito, débito, reserva e captura.
    /// </summary>
    public Transaction ApplyReversal(Transaction originalTransaction, string description, Guid idempotencyKey)
    {
        EnsureAccountIsActive();

        if (originalTransaction.AccountId != Id)
            throw new DomainException("A transação original não pertence a esta conta.");

        if (originalTransaction.Status == TransactionStatus.Reversed)
            throw new DomainException("Esta transação já foi estornada.");

        if (originalTransaction.Status != TransactionStatus.Completed)
            throw new DomainException("Somente transações completadas podem ser estornadas.");

        var money = Money.Create(originalTransaction.Amount);

        switch (originalTransaction.Type)
        {
            case TransactionType.Credit:
                AvailableBalance = Money.CreateAllowNegative(AvailableBalance.Amount - money.Amount);
                break;

            case TransactionType.Debit:
                AvailableBalance = AvailableBalance.Add(money);
                break;

            case TransactionType.Reserve:
                ReservedBalance = Money.CreateAllowNegative(ReservedBalance.Amount - money.Amount);
                AvailableBalance = AvailableBalance.Add(money);
                break;

            case TransactionType.Capture:
                AvailableBalance = AvailableBalance.Add(money);
                break;

            default:
                throw new DomainException($"Tipo de transação '{originalTransaction.Type}' não suporta estorno.");
        }

        originalTransaction.MarkAsReversed();
        SetUpdatedAt();

        var reversalTransaction = Transaction.Create(
            Id, TransactionType.Reversal, originalTransaction.Amount,
            description, idempotencyKey, originalTransaction.Id);

        reversalTransaction.Complete();
        _transactions.Add(reversalTransaction);

        AddDomainEvent(new TransactionReversedEvent(
            reversalTransaction.Id, originalTransaction.Id, Id, originalTransaction.Amount));

        return reversalTransaction;
    }

    public void Deactivate()
    {
        if (Status != AccountStatus.Active)
            throw new DomainException("Somente contas ativas podem ser desativadas.");

        if (ReservedBalance > Money.Zero)
            throw new DomainException("Não é possível desativar conta com saldo reservado.");

        Status = AccountStatus.Inactive;
        SetUpdatedAt();
    }

    public void Activate()
    {
        if (Status == AccountStatus.Active)
            throw new DomainException("Conta já está ativa.");

        if (Status == AccountStatus.Closed)
            throw new DomainException("Contas encerradas não podem ser reativadas.");

        Status = AccountStatus.Active;
        SetUpdatedAt();
    }

    public void Block()
    {
        if (Status != AccountStatus.Active)
            throw new DomainException("Somente contas ativas podem ser bloqueadas.");

        Status = AccountStatus.Blocked;
        SetUpdatedAt();
    }

    public void UpdateCreditLimit(decimal newLimit)
    {
        EnsureAccountIsActive();
        CreditLimit = Money.Create(newLimit);
        SetUpdatedAt();
    }

    private void EnsureAccountIsActive()
    {
        if (Status != AccountStatus.Active)
            throw new DomainException($"Conta não está ativa. Status atual: {Status}");
    }

    private static string GenerateAccountNumber()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = Random.Shared.Next(1000, 9999);
        return $"{timestamp}{random}";
    }
}
