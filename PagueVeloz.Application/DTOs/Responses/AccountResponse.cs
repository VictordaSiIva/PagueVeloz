namespace PagueVeloz.Application.DTOs.Responses;

public sealed record AccountResponse(
    Guid Id,
    Guid ClientId,
    string AccountNumber,
    string Status,
    decimal AvailableBalance,
    decimal ReservedBalance,
    decimal CreditLimit,
    decimal OperationalBalance,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
