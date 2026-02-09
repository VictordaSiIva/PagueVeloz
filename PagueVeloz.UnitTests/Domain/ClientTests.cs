using FluentAssertions;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Exceptions;

namespace PagueVeloz.UnitTests.Domain;

public class ClientTests
{
    [Fact]
    public void Create_WithValidData_ShouldCreateClient()
    {
        var client = Client.Create("João Silva", "52998224725", "joao@email.com");

        client.Name.Should().Be("João Silva");
        client.Cpf.Value.Should().Be("52998224725");
        client.Email.Value.Should().Be("joao@email.com");
        client.IsActive.Should().BeTrue();
        client.Id.Should().NotBeEmpty();
        client.DomainEvents.Should().HaveCount(1);
    }

    [Fact]
    public void Create_WithEmptyName_ShouldThrowDomainException()
    {
        var act = () => Client.Create("", "52998224725", "joao@email.com");

        act.Should().Throw<DomainException>()
            .WithMessage("*Nome*");
    }

    [Fact]
    public void Update_WithValidData_ShouldUpdateClient()
    {
        var client = Client.Create("João Silva", "52998224725", "joao@email.com");
        client.ClearDomainEvents();

        client.Update("Maria Santos", "maria@email.com");

        client.Name.Should().Be("Maria Santos");
        client.Email.Value.Should().Be("maria@email.com");
        client.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void AddAccount_ShouldCreateAccountForClient()
    {
        var client = Client.Create("João Silva", "52998224725", "joao@email.com");
        client.ClearDomainEvents();

        var account = client.AddAccount(1000m);

        account.Should().NotBeNull();
        account.ClientId.Should().Be(client.Id);
        account.CreditLimit.Amount.Should().Be(1000m);
        client.Accounts.Should().HaveCount(1);
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveToFalse()
    {
        var client = Client.Create("João Silva", "52998224725", "joao@email.com");

        client.Deactivate();

        client.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Activate_ShouldSetIsActiveToTrue()
    {
        var client = Client.Create("João Silva", "52998224725", "joao@email.com");
        client.Deactivate();

        client.Activate();

        client.IsActive.Should().BeTrue();
    }
}
