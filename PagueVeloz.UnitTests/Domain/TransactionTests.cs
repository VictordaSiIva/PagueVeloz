using FluentAssertions;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Enums;

namespace PagueVeloz.UnitTests.Domain;

public class TransactionTests
{
    private Account CreateActiveAccountWithBalance(decimal balance = 500m, decimal creditLimit = 500m)
    {
        var client = Client.Create("João Silva", "52998224725", "joao@email.com");
        var account = client.AddAccount(creditLimit);
        if (balance > 0)
            account.ApplyCredit(balance, "Depósito inicial", Guid.NewGuid());
        return account;
    }

    [Fact]
    public void CreditTransaction_ShouldHaveCorrectProperties()
    {
        var account = CreateActiveAccountWithBalance(0m);

        var transaction = account.ApplyCredit(100m, "Depósito", Guid.NewGuid());

        transaction.AccountId.Should().Be(account.Id);
        transaction.Amount.Should().Be(100m);
        transaction.Description.Should().Be("Depósito");
        transaction.Type.Should().Be(TransactionType.Credit);
        transaction.Status.Should().Be(TransactionStatus.Completed);
        transaction.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public void DebitTransaction_ShouldHaveCorrectProperties()
    {
        var account = CreateActiveAccountWithBalance(500m);

        var transaction = account.ApplyDebit(50m, "Pagamento", Guid.NewGuid());

        transaction.Type.Should().Be(TransactionType.Debit);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ReserveTransaction_ShouldHaveCompletedStatus()
    {
        var account = CreateActiveAccountWithBalance(500m);

        var transaction = account.ApplyReserve(200m, "Reserva", Guid.NewGuid());

        transaction.Type.Should().Be(TransactionType.Reserve);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void CaptureTransaction_ShouldReferenceOriginalTransaction()
    {
        var account = CreateActiveAccountWithBalance(500m);
        var reserve = account.ApplyReserve(200m, "Reserva", Guid.NewGuid());

        var transaction = account.ApplyCapture(
            100m, "Captura", Guid.NewGuid(), reserve.Id);

        transaction.Type.Should().Be(TransactionType.Capture);
        transaction.OriginalTransactionId.Should().Be(reserve.Id);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ReversalTransaction_ShouldReferenceOriginalTransaction()
    {
        var account = CreateActiveAccountWithBalance(500m);
        var credit = account.ApplyCredit(100m, "Depósito extra", Guid.NewGuid());

        var transaction = account.ApplyReversal(
            credit, "Estorno", Guid.NewGuid());

        transaction.Type.Should().Be(TransactionType.Reversal);
        transaction.OriginalTransactionId.Should().Be(credit.Id);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void MarkAsReversed_ShouldChangeStatus()
    {
        var account = CreateActiveAccountWithBalance(500m);
        var credit = account.ApplyCredit(100m, "Depósito", Guid.NewGuid());

        account.ApplyReversal(credit, "Estorno", Guid.NewGuid());

        credit.Status.Should().Be(TransactionStatus.Reversed);
    }

    [Fact]
    public void Transaction_ShouldHaveIdempotencyKey()
    {
        var account = CreateActiveAccountWithBalance(0m);
        var idempotencyKey = Guid.NewGuid();

        var transaction = account.ApplyCredit(100m, "Depósito", idempotencyKey);

        transaction.IdempotencyKey.Should().Be(idempotencyKey);
    }

    [Fact]
    public void Transaction_ShouldHaveCreatedAt()
    {
        var account = CreateActiveAccountWithBalance(0m);

        var transaction = account.ApplyCredit(100m, "Depósito", Guid.NewGuid());

        transaction.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}
