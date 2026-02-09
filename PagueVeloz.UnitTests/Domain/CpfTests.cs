using FluentAssertions;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.UnitTests.Domain;

public class CpfTests
{
    [Theory]
    [InlineData("52998224725")]
    [InlineData("529.982.247-25")]
    public void Create_WithValidCpf_ShouldCreateCpf(string cpf)
    {
        var result = Cpf.Create(cpf);

        result.Value.Should().Be("52998224725");
    }

    [Fact]
    public void Create_WithEmptyCpf_ShouldThrowDomainException()
    {
        var act = () => Cpf.Create("");

        act.Should().Throw<DomainException>()
            .WithMessage("*vazio*");
    }

    [Fact]
    public void Create_WithInvalidLength_ShouldThrowDomainException()
    {
        var act = () => Cpf.Create("1234567");

        act.Should().Throw<DomainException>()
            .WithMessage("*11 dígitos*");
    }

    [Fact]
    public void Create_WithAllSameDigits_ShouldThrowDomainException()
    {
        var act = () => Cpf.Create("11111111111");

        act.Should().Throw<DomainException>()
            .WithMessage("*inválido*");
    }

    [Fact]
    public void Create_WithInvalidCheckDigits_ShouldThrowDomainException()
    {
        var act = () => Cpf.Create("12345678901");

        act.Should().Throw<DomainException>()
            .WithMessage("*inválido*");
    }

    [Fact]
    public void Formatted_ShouldReturnFormattedCpf()
    {
        var cpf = Cpf.Create("52998224725");

        cpf.Formatted.Should().Be("529.982.247-25");
    }

    [Fact]
    public void Equality_SameCpf_ShouldBeEqual()
    {
        var cpf1 = Cpf.Create("52998224725");
        var cpf2 = Cpf.Create("529.982.247-25");

        cpf1.Should().Be(cpf2);
    }

    [Fact]
    public void Equality_DifferentCpf_ShouldNotBeEqual()
    {
        var cpf1 = Cpf.Create("52998224725");
        var cpf2 = Cpf.Create("11144477735");

        cpf1.Should().NotBe(cpf2);
    }
}
