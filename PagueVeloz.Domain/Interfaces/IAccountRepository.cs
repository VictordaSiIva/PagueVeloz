using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Domain.Interfaces;

/// <summary>
/// Contrato de repositório para a entidade Account.
/// Inclui suporte a lock pessimista para controle de concorrência.
/// </summary>
public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Account?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Account>> GetByClientIdAsync(Guid clientId, CancellationToken cancellationToken = default);
    Task AddAsync(Account account, CancellationToken cancellationToken = default);
    void Update(Account account);
}
