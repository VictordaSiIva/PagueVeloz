namespace PagueVeloz.Application.DTOs.Responses;

public sealed record ClientResponse(
    Guid Id,
    string Name,
    string Cpf,
    string Email,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<AccountSummaryResponse> Accounts);

public sealed record AccountSummaryResponse(
    Guid Id,
    string AccountNumber,
    string Status,
    decimal AvailableBalance,
    decimal ReservedBalance,
    decimal CreditLimit);
