using System.Text.Json;
using Microsoft.Extensions.Logging;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Interfaces;
using PagueVeloz.Infrastructure.Data;
using Polly;
using Polly.Retry;

namespace PagueVeloz.Infrastructure.EventBus;

/// <summary>
/// Implementação in-memory do Event Bus com suporte a:
/// - Retry com backoff exponencial (Polly)
/// - Transactional Outbox Pattern
/// - Simulação de falhas para demonstrar resiliência
/// - Logging estruturado de eventos
/// </summary>
public sealed class InMemoryEventBus : IEventBus
{
    private readonly ILogger<InMemoryEventBus> _logger;
    private readonly AppDbContext _dbContext;
    private readonly ResiliencePipeline _retryPipeline;
    private static int _publishCount;
    private static readonly object _lock = new();

    public InMemoryEventBus(ILogger<InMemoryEventBus> logger, AppDbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;

        // Pipeline de resiliência com retry e backoff exponencial
        _retryPipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromMilliseconds(200),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                OnRetry = args =>
                {
                    _logger.LogWarning(
                        "Retry {AttemptNumber} para publicação de evento. Delay: {Delay}ms",
                        args.AttemptNumber,
                        args.RetryDelay.TotalMilliseconds);
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : DomainEvent
    {
        var eventType = domainEvent.EventType;
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        _logger.LogInformation(
            "Publicando evento {EventType} (ID: {EventId}) às {OccurredAt}",
            eventType, domainEvent.EventId, domainEvent.OccurredAt);

        try
        {
            await _retryPipeline.ExecuteAsync(async token =>
            {
                // Simular falha intermitente a cada 5 publicações para demonstrar resiliência
                SimulateIntermittentFailure();

                // Persistir no outbox para garantia de entrega
                var outboxMessage = OutboxMessage.Create(eventType, payload);
                outboxMessage.MarkAsProcessed();

                await _dbContext.OutboxMessages.AddAsync(outboxMessage, token);
                await _dbContext.SaveChangesAsync(token);

                _logger.LogInformation(
                    "Evento {EventType} publicado com sucesso (Outbox ID: {OutboxId})",
                    eventType, outboxMessage.Id);

            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Falha ao publicar evento {EventType} após todas as tentativas de retry. " +
                "Evento será persistido no outbox para processamento posterior.",
                eventType);

            // Salvar no outbox como não processado para reprocessamento futuro
            var failedMessage = OutboxMessage.Create(eventType, payload);
            failedMessage.IncrementRetry(ex.Message);

            await _dbContext.OutboxMessages.AddAsync(failedMessage, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Simula falhas intermitentes para demonstrar o mecanismo de retry.
    /// A cada 5 publicações, uma falha é simulada.
    /// </summary>
    private static void SimulateIntermittentFailure()
    {
        int count;
        lock (_lock)
        {
            _publishCount++;
            count = _publishCount;
        }

        if (count % 5 == 0)
        {
            throw new InvalidOperationException(
                $"[SIMULAÇÃO] Falha intermitente na publicação do evento (contagem: {count}).");
        }
    }
}
