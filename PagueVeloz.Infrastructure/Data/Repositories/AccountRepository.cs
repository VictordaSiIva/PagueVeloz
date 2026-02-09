using Microsoft.EntityFrameworkCore;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Infrastructure.Data.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly AppDbContext _context;

    public AccountRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    /// <summary>
    /// Obtém a conta com lock pessimista (SELECT ... FOR UPDATE) para controle de concorrência.
    /// Em ambiente InMemory, utiliza apenas o tracking do EF Core.
    /// </summary>
    public async Task<Account?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (_context.Database.IsInMemory())
        {
            return await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        }

        // Lock pessimista via raw SQL para PostgreSQL
        return await _context.Accounts
            .FromSqlInterpolated($"SELECT * FROM accounts WHERE id = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Account>> GetByClientIdAsync(
        Guid clientId, CancellationToken cancellationToken = default)
    {
        return await _context.Accounts
            .Where(a => a.ClientId == clientId)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        await _context.Accounts.AddAsync(account, cancellationToken);
    }

    public void Update(Account account)
    {
        _context.Accounts.Update(account);
    }
}
