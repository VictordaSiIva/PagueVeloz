namespace PagueVeloz.Domain.Common;

/// <summary>
/// Classe base abstrata para todos os eventos de domínio.
/// Segue o padrão de Domain Events do DDD para desacoplamento.
/// </summary>
public abstract class DomainEvent
{
    public Guid EventId { get; }
    public DateTime OccurredAt { get; }
    public string EventType => GetType().Name;

    protected DomainEvent()
    {
        EventId = Guid.NewGuid();
        OccurredAt = DateTime.UtcNow;
    }
}
