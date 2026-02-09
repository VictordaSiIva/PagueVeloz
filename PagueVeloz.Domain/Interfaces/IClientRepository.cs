using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Domain.Interfaces;

/// <summary>
/// Contrato de repositório para o aggregate root Client.
/// </summary>
public interface IClientRepository
{
    Task<Client?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Client?> GetByCpfAsync(string cpf, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Client>> GetAllAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Client client, CancellationToken cancellationToken = default);
    void Update(Client client);
    Task<bool> ExistsByCpfAsync(string cpf, CancellationToken cancellationToken = default);
}
