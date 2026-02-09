using FluentAssertions;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Enums;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.UnitTests.Domain;

public class AccountTests
{
    private Account CreateActiveAccount(decimal creditLimit = 500m)
    {
        var client = Client.Create("João Silva", "52998224725", "joao@email.com");
        return client.AddAccount(creditLimit);
    }

    // ===== CRÉDITO =====

    [Fact]
    public void ApplyCredit_WithValidAmount_ShouldIncreaseBalance()
    {
        var account = CreateActiveAccount();

        var transaction = account.ApplyCredit(100m, "Depósito", Guid.NewGuid());

        account.AvailableBalance.Amount.Should().Be(100m);
        transaction.Type.Should().Be(TransactionType.Credit);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ApplyCredit_WithZeroAmount_ShouldThrowDomainException()
    {
        var account = CreateActiveAccount();

        var act = () => account.ApplyCredit(0m, "Depósito", Guid.NewGuid());

        act.Should().Throw<DomainException>()
            .WithMessage("*maior que zero*");
    }

    // ===== DÉBITO =====

    [Fact]
    public void ApplyDebit_WithSufficientBalance_ShouldDecreaseBalance()
    {
        var account = CreateActiveAccount();
        account.ApplyCredit(200m, "Depósito", Guid.NewGuid());

        var transaction = account.ApplyDebit(50m, "Pagamento", Guid.NewGuid());

        account.AvailableBalance.Amount.Should().Be(150m);
        transaction.Type.Should().Be(TransactionType.Debit);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ApplyDebit_WithCreditLimit_ShouldAllowNegativeBalance()
    {
        var account = CreateActiveAccount(500m);

        var transaction = account.ApplyDebit(300m, "Pagamento", Guid.NewGuid());

        // Saldo disponível fica negativo, coberto pelo limite de crédito
        account.AvailableBalance.Amount.Should().Be(-300m);
        account.OperationalBalance.Amount.Should().Be(200m);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ApplyDebit_ExceedingOperationalBalance_ShouldThrowDomainException()
    {
        var account = CreateActiveAccount(100m);

        var act = () => account.ApplyDebit(200m, "Pagamento", Guid.NewGuid());

        act.Should().Throw<DomainException>()
            .WithMessage("*insuficiente*");
    }

    // ===== RESERVA =====

    [Fact]
    public void ApplyReserve_WithSufficientBalance_ShouldReserveAmount()
    {
        var account = CreateActiveAccount();
        account.ApplyCredit(500m, "Depósito", Guid.NewGuid());

        var transaction = account.ApplyReserve(200m, "Reserva hotel", Guid.NewGuid());

        account.AvailableBalance.Amount.Should().Be(300m);
        account.ReservedBalance.Amount.Should().Be(200m);
        transaction.Type.Should().Be(TransactionType.Reserve);
        transaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ApplyReserve_ExceedingOperationalBalance_ShouldThrowDomainException()
    {
        var account = CreateActiveAccount(0m);

        var act = () => account.ApplyReserve(100m, "Reserva", Guid.NewGuid());

        act.Should().Throw<DomainException>()
            .WithMessage("*insuficiente*");
    }

    // ===== CAPTURA =====

    [Fact]
    public void ApplyCapture_WithValidReserve_ShouldCaptureAmount()
    {
        var account = CreateActiveAccount();
        account.ApplyCredit(500m, "Depósito", Guid.NewGuid());
        var reserveTransaction = account.ApplyReserve(200m, "Reserva", Guid.NewGuid());

        var captureTransaction = account.ApplyCapture(
            150m, "Captura parcial", Guid.NewGuid(), reserveTransaction.Id);

        account.ReservedBalance.Amount.Should().Be(50m);
        captureTransaction.Type.Should().Be(TransactionType.Capture);
        captureTransaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ApplyCapture_ExceedingReservedAmount_ShouldThrowDomainException()
    {
        var account = CreateActiveAccount();
        account.ApplyCredit(500m, "Depósito", Guid.NewGuid());
        account.ApplyReserve(100m, "Reserva", Guid.NewGuid());

        var act = () => account.ApplyCapture(200m, "Captura", Guid.NewGuid(), Guid.NewGuid());

        act.Should().Throw<DomainException>()
            .WithMessage("*reservado*");
    }

    // ===== ESTORNO =====

    [Fact]
    public void ApplyReversal_OfCredit_ShouldDecreaseBalance()
    {
        var account = CreateActiveAccount(500m);
        var creditTransaction = account.ApplyCredit(300m, "Depósito", Guid.NewGuid());

        var reversalTransaction = account.ApplyReversal(
            creditTransaction, "Estorno do depósito", Guid.NewGuid());

        account.AvailableBalance.Amount.Should().Be(0m);
        reversalTransaction.Type.Should().Be(TransactionType.Reversal);
        reversalTransaction.Status.Should().Be(TransactionStatus.Completed);
        creditTransaction.Status.Should().Be(TransactionStatus.Reversed);
    }

    [Fact]
    public void ApplyReversal_OfDebit_ShouldIncreaseBalance()
    {
        var account = CreateActiveAccount(500m);
        account.ApplyCredit(500m, "Depósito", Guid.NewGuid());
        var debitTransaction = account.ApplyDebit(200m, "Pagamento", Guid.NewGuid());

        var reversalTransaction = account.ApplyReversal(
            debitTransaction, "Estorno do pagamento", Guid.NewGuid());

        account.AvailableBalance.Amount.Should().Be(500m);
        reversalTransaction.Status.Should().Be(TransactionStatus.Completed);
    }

    [Fact]
    public void ApplyReversal_OfAlreadyReversedTransaction_ShouldThrowDomainException()
    {
        var account = CreateActiveAccount(500m);
        var creditTransaction = account.ApplyCredit(300m, "Depósito", Guid.NewGuid());
        account.ApplyReversal(creditTransaction, "Primeiro estorno", Guid.NewGuid());

        var act = () => account.ApplyReversal(creditTransaction, "Segundo estorno", Guid.NewGuid());

        act.Should().Throw<DomainException>()
            .WithMessage("*já foi estornada*");
    }

    [Fact]
    public void ApplyReversal_OfReserve_ShouldReleaseReservedAmount()
    {
        var account = CreateActiveAccount();
        account.ApplyCredit(500m, "Depósito", Guid.NewGuid());
        var reserveTransaction = account.ApplyReserve(200m, "Reserva", Guid.NewGuid());

        var reversalTransaction = account.ApplyReversal(
            reserveTransaction, "Cancelamento da reserva", Guid.NewGuid());

        account.AvailableBalance.Amount.Should().Be(500m);
        account.ReservedBalance.Amount.Should().Be(0m);
        reversalTransaction.Status.Should().Be(TransactionStatus.Completed);
    }

    // ===== SALDO OPERACIONAL =====

    [Fact]
    public void OperationalBalance_ShouldIncludeCreditLimit()
    {
        var account = CreateActiveAccount(1000m);

        account.OperationalBalance.Amount.Should().Be(1000m);
    }

    [Fact]
    public void OperationalBalance_ShouldConsiderAvailableAndCreditLimit()
    {
        var account = CreateActiveAccount(500m);
        account.ApplyCredit(300m, "Depósito", Guid.NewGuid());

        account.OperationalBalance.Amount.Should().Be(800m);
    }

    // ===== STATUS =====

    [Fact]
    public void NewAccount_ShouldHaveActiveStatus()
    {
        var account = CreateActiveAccount();

        account.Status.Should().Be(AccountStatus.Active);
    }

    // ===== DOMAIN EVENTS =====

    [Fact]
    public void ApplyCredit_ShouldRaiseDomainEvent()
    {
        var account = CreateActiveAccount();
        account.ClearDomainEvents();

        account.ApplyCredit(100m, "Depósito", Guid.NewGuid());

        account.DomainEvents.Should().HaveCount(1);
    }

    // ===== CONCORRÊNCIA =====

    [Fact]
    public void MultipleOperations_ShouldMaintainConsistentBalance()
    {
        var account = CreateActiveAccount(1000m);

        account.ApplyCredit(500m, "Depósito 1", Guid.NewGuid());
        account.ApplyCredit(300m, "Depósito 2", Guid.NewGuid());
        account.ApplyDebit(200m, "Pagamento 1", Guid.NewGuid());
        var reserve = account.ApplyReserve(100m, "Reserva 1", Guid.NewGuid());
        account.ApplyCapture(50m, "Captura 1", Guid.NewGuid(), reserve.Id);

        account.AvailableBalance.Amount.Should().Be(500m);
        account.ReservedBalance.Amount.Should().Be(50m);
    }

    // ===== BLOQUEIO E DESATIVAÇÃO =====

    [Fact]
    public void Deactivate_ActiveAccount_ShouldSucceed()
    {
        var account = CreateActiveAccount();

        account.Deactivate();

        account.Status.Should().Be(AccountStatus.Inactive);
    }

    [Fact]
    public void Block_ActiveAccount_ShouldSucceed()
    {
        var account = CreateActiveAccount();

        account.Block();

        account.Status.Should().Be(AccountStatus.Blocked);
    }

    [Fact]
    public void ApplyCredit_OnInactiveAccount_ShouldThrowDomainException()
    {
        var account = CreateActiveAccount();
        account.Deactivate();

        var act = () => account.ApplyCredit(100m, "Depósito", Guid.NewGuid());

        act.Should().Throw<DomainException>()
            .WithMessage("*não está ativa*");
    }
}
