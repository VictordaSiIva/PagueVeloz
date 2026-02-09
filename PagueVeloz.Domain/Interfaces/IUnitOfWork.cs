namespace PagueVeloz.Domain.Interfaces;

/// <summary>
/// Contrato do padrão Unit of Work para garantir atomicidade
/// das operações transacionais e publicação de eventos de domínio.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IClientRepository Clients { get; }
    IAccountRepository Accounts { get; }
    ITransactionRepository Transactions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
