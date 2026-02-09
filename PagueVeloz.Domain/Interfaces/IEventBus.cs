using PagueVeloz.Domain.Common;

namespace PagueVeloz.Domain.Interfaces;

/// <summary>
/// Contrato para publicação de eventos de domínio.
/// A implementação deve suportar retry com backoff exponencial.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : DomainEvent;
}
