namespace PagueVeloz.Application.DTOs.Responses;

public sealed record TransferResponse(
    Guid DebitTransactionId,
    Guid CreditTransactionId,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    DateTime CompletedAt);
