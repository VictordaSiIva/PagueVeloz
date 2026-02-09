using FluentAssertions;
using PagueVeloz.Domain.Common;

namespace PagueVeloz.UnitTests.Domain;

public class ResultTests
{
    [Fact]
    public void Success_ShouldCreateSuccessResult()
    {
        var result = Result.Success("value");

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be("value");
    }

    [Fact]
    public void Failure_ShouldCreateFailureResult()
    {
        var result = Result.Failure<string>("Erro");

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("Erro");
    }

    [Fact]
    public void NonGenericSuccess_ShouldCreateSuccessResult()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void NonGenericFailure_ShouldCreateFailureResult()
    {
        var result = Result.Failure("Erro");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("Erro");
    }
}
