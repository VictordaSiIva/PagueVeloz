using PagueVeloz.Domain.Common;

namespace PagueVeloz.Domain.Events;

public sealed class AccountCreatedEvent : DomainEvent
{
    public Guid AccountId { get; }
    public Guid ClientId { get; }
    public decimal CreditLimit { get; }

    public AccountCreatedEvent(Guid accountId, Guid clientId, decimal creditLimit)
    {
        AccountId = accountId;
        ClientId = clientId;
        CreditLimit = creditLimit;
    }
}
