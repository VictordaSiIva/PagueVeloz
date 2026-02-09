namespace PagueVeloz.Application.DTOs.Responses;

public sealed record TransactionResponse(
    Guid Id,
    Guid AccountId,
    string Type,
    decimal Amount,
    string Description,
    string Status,
    Guid IdempotencyKey,
    Guid? OriginalTransactionId,
    DateTime CreatedAt,
    DateTime? CompletedAt);
