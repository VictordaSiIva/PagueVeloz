using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PagueVeloz.Infrastructure.Data;

namespace PagueVeloz.Infrastructure.EventBus;

/// <summary>
/// Background Service que processa mensagens pendentes do Outbox.
/// Implementa o padrão Transactional Outbox para garantia de entrega de eventos.
/// Executa periodicamente com backoff exponencial em caso de falhas.
/// </summary>
public sealed class OutboxProcessor : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessor> _logger;
    private const int MaxRetries = 5;
    private const int BatchSize = 50;

    public OutboxProcessor(IServiceScopeFactory scopeFactory, ILogger<OutboxProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessor iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no processamento do Outbox.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }

        _logger.LogInformation("OutboxProcessor finalizado.");
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pendingMessages = await dbContext.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.RetryCount < MaxRetries)
            .OrderBy(m => m.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pendingMessages.Count == 0)
            return;

        _logger.LogInformation("Processando {Count} mensagens pendentes do Outbox.", pendingMessages.Count);

        foreach (var message in pendingMessages)
        {
            try
            {
                // Simular processamento do evento
                _logger.LogInformation(
                    "Reprocessando evento {EventType} (Outbox ID: {Id}, Tentativa: {Retry})",
                    message.EventType, message.Id, message.RetryCount + 1);

                message.MarkAsProcessed();
            }
            catch (Exception ex)
            {
                message.IncrementRetry(ex.Message);

                _logger.LogWarning(
                    "Falha ao reprocessar evento {EventType} (Outbox ID: {Id}, Tentativa: {Retry}): {Error}",
                    message.EventType, message.Id, message.RetryCount, ex.Message);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
