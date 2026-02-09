using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Application.Mappings;

/// <summary>
/// Extension methods para mapeamento de entidades de domínio para DTOs de resposta.
/// Abordagem sem dependência de bibliotecas externas de mapeamento.
/// </summary>
public static class MappingExtensions
{
    public static ClientResponse ToResponse(this Client client)
    {
        return new ClientResponse(
            client.Id,
            client.Name,
            client.Cpf.Formatted,
            client.Email.Value,
            client.IsActive,
            client.CreatedAt,
            client.UpdatedAt,
            client.Accounts.Select(a => a.ToSummaryResponse()).ToList());
    }

    public static AccountSummaryResponse ToSummaryResponse(this Account account)
    {
        return new AccountSummaryResponse(
            account.Id,
            account.AccountNumber,
            account.Status.ToString(),
            account.AvailableBalance.Amount,
            account.ReservedBalance.Amount,
            account.CreditLimit.Amount);
    }

    public static AccountResponse ToResponse(this Account account)
    {
        return new AccountResponse(
            account.Id,
            account.ClientId,
            account.AccountNumber,
            account.Status.ToString(),
            account.AvailableBalance.Amount,
            account.ReservedBalance.Amount,
            account.CreditLimit.Amount,
            account.OperationalBalance.Amount,
            account.CreatedAt,
            account.UpdatedAt);
    }

    public static TransactionResponse ToResponse(this Transaction transaction)
    {
        return new TransactionResponse(
            transaction.Id,
            transaction.AccountId,
            transaction.Type.ToString(),
            transaction.Amount,
            transaction.Description,
            transaction.Status.ToString(),
            transaction.IdempotencyKey,
            transaction.OriginalTransactionId,
            transaction.CreatedAt,
            transaction.CompletedAt);
    }
}
