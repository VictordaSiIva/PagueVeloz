using Microsoft.EntityFrameworkCore;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Infrastructure.Data.Repositories;

public sealed class ClientRepository : IClientRepository
{
    private readonly AppDbContext _context;

    public ClientRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Client?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Clients
            .Include(c => c.Accounts)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Client?> GetByCpfAsync(string cpf, CancellationToken cancellationToken = default)
    {
        return await _context.Clients
            .Include(c => c.Accounts)
            .FirstOrDefaultAsync(c => c.Cpf.Value == cpf, cancellationToken);
    }

    public async Task<IReadOnlyList<Client>> GetAllAsync(
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return await _context.Clients
            .Include(c => c.Accounts)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Clients.CountAsync(cancellationToken);
    }

    public async Task AddAsync(Client client, CancellationToken cancellationToken = default)
    {
        await _context.Clients.AddAsync(client, cancellationToken);
    }

    public void Update(Client client)
    {
        _context.Clients.Update(client);
    }

    public async Task<bool> ExistsByCpfAsync(string cpf, CancellationToken cancellationToken = default)
    {
        return await _context.Clients.AnyAsync(c => c.Cpf.Value == cpf, cancellationToken);
    }
}
