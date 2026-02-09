namespace PagueVeloz.Application.DTOs.Requests;

public sealed record TransactionRequest(
    Guid AccountId,
    decimal Amount,
    string Description,
    Guid IdempotencyKey);

public sealed record CaptureRequest(
    Guid AccountId,
    Guid OriginalTransactionId,
    decimal Amount,
    string Description,
    Guid IdempotencyKey);

public sealed record ReversalRequest(
    Guid AccountId,
    Guid OriginalTransactionId,
    string Description,
    Guid IdempotencyKey);

public sealed record TransferRequest(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    string Description,
    Guid IdempotencyKey);
