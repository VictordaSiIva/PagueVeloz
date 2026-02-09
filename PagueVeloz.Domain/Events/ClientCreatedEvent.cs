using PagueVeloz.Domain.Common;

namespace PagueVeloz.Domain.Events;

public sealed class ClientCreatedEvent : DomainEvent
{
    public Guid ClientId { get; }
    public string Name { get; }
    public string Cpf { get; }

    public ClientCreatedEvent(Guid clientId, string name, string cpf)
    {
        ClientId = clientId;
        Name = name;
        Cpf = cpf;
    }
}
