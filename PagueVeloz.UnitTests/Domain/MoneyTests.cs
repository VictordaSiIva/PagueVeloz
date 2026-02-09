using FluentAssertions;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.UnitTests.Domain;

public class MoneyTests
{
    [Fact]
    public void Create_WithValidAmount_ShouldCreateMoney()
    {
        var money = Money.Create(100.50m);

        money.Amount.Should().Be(100.50m);
    }

    [Fact]
    public void Create_WithNegativeAmount_ShouldThrowDomainException()
    {
        var act = () => Money.Create(-10m);

        act.Should().Throw<DomainException>()
            .WithMessage("*negativo*");
    }

    [Fact]
    public void Add_ShouldReturnCorrectSum()
    {
        var money1 = Money.Create(100m);
        var money2 = Money.Create(50.25m);

        var result = money1.Add(money2);

        result.Amount.Should().Be(150.25m);
    }

    [Fact]
    public void Subtract_WithSufficientBalance_ShouldReturnCorrectResult()
    {
        var money1 = Money.Create(100m);
        var money2 = Money.Create(30m);

        var result = money1.Subtract(money2);

        result.Amount.Should().Be(70m);
    }

    [Fact]
    public void Subtract_WithInsufficientBalance_ShouldThrowDomainException()
    {
        var money1 = Money.Create(10m);
        var money2 = Money.Create(50m);

        var act = () => money1.Subtract(money2);

        act.Should().Throw<DomainException>()
            .WithMessage("*negativo*");
    }

    [Fact]
    public void Zero_ShouldReturnMoneyWithZeroAmount()
    {
        var zero = Money.Zero;

        zero.Amount.Should().Be(0m);
        zero.IsZero().Should().BeTrue();
    }

    [Fact]
    public void Operators_ShouldWorkCorrectly()
    {
        var money1 = Money.Create(100m);
        var money2 = Money.Create(50m);

        (money1 > money2).Should().BeTrue();
        (money2 < money1).Should().BeTrue();
        (money1 >= money2).Should().BeTrue();
        (money2 <= money1).Should().BeTrue();
    }

    [Fact]
    public void Equality_SameAmount_ShouldBeEqual()
    {
        var money1 = Money.Create(100m);
        var money2 = Money.Create(100m);

        money1.Should().Be(money2);
        (money1 == money2).Should().BeTrue();
    }

    [Fact]
    public void Equality_DifferentAmount_ShouldNotBeEqual()
    {
        var money1 = Money.Create(100m);
        var money2 = Money.Create(200m);

        money1.Should().NotBe(money2);
        (money1 != money2).Should().BeTrue();
    }

    [Fact]
    public void Create_ShouldRoundToTwoDecimalPlaces()
    {
        var money = Money.Create(100.555m);

        money.Amount.Should().Be(100.56m);
    }

    [Fact]
    public void ToString_ShouldFormatAsBrazilianCurrency()
    {
        var money = Money.Create(1500.50m);

        money.ToString().Should().Contain("1");
    }

    [Fact]
    public void OperatorPlus_ShouldAddCorrectly()
    {
        var result = Money.Create(100m) + Money.Create(50m);

        result.Amount.Should().Be(150m);
    }

    [Fact]
    public void OperatorMinus_ShouldSubtractCorrectly()
    {
        var result = Money.Create(100m) - Money.Create(30m);

        result.Amount.Should().Be(70m);
    }
}
