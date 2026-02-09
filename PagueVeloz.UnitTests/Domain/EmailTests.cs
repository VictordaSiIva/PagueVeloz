using FluentAssertions;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.UnitTests.Domain;

public class EmailTests
{
    [Theory]
    [InlineData("teste@email.com")]
    [InlineData("TESTE@EMAIL.COM")]
    [InlineData("user.name+tag@domain.co")]
    public void Create_WithValidEmail_ShouldCreateEmail(string email)
    {
        var result = Email.Create(email);

        result.Value.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Create_WithEmptyEmail_ShouldThrowDomainException()
    {
        var act = () => Email.Create("");

        act.Should().Throw<DomainException>()
            .WithMessage("*vazio*");
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("@domain.com")]
    [InlineData("user@")]
    public void Create_WithInvalidFormat_ShouldThrowDomainException(string email)
    {
        var act = () => Email.Create(email);

        act.Should().Throw<DomainException>()
            .WithMessage("*inválido*");
    }

    [Fact]
    public void Create_ShouldNormalizeToLowerCase()
    {
        var email = Email.Create("TESTE@EMAIL.COM");

        email.Value.Should().Be("teste@email.com");
    }

    [Fact]
    public void Equality_SameEmail_ShouldBeEqual()
    {
        var email1 = Email.Create("teste@email.com");
        var email2 = Email.Create("TESTE@EMAIL.COM");

        email1.Should().Be(email2);
    }
}
