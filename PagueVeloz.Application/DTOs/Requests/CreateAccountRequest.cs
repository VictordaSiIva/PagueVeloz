namespace PagueVeloz.Application.DTOs.Requests;

public sealed record CreateAccountRequest(
    Guid ClientId,
    decimal CreditLimit);
