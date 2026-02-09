using PagueVeloz.Domain.Common;

namespace PagueVeloz.Domain.Entities;

/// <summary>
/// Entidade para o padrão Transactional Outbox.
/// Garante que eventos de domínio sejam publicados de forma confiável,
/// mesmo em cenários de falha, através de persistência transacional.
/// </summary>
public class OutboxMessage : Entity
{
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime? ProcessedAt { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(string eventType, string payload)
    {
        return new OutboxMessage
        {
            EventType = eventType,
            Payload = payload,
            RetryCount = 0
        };
    }

    public void MarkAsProcessed()
    {
        ProcessedAt = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void IncrementRetry(string? error = null)
    {
        RetryCount++;
        Error = error;
        SetUpdatedAt();
    }

    public bool CanRetry(int maxRetries = 5) => RetryCount < maxRetries;
}
