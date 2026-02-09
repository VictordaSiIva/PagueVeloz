using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PagueVeloz.Domain.Interfaces;
using PagueVeloz.Infrastructure.Data;
using PagueVeloz.Infrastructure.Data.Repositories;
using PagueVeloz.Infrastructure.EventBus;

namespace PagueVeloz.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrEmpty(connectionString))
        {
            // Fallback para InMemory em ambiente de desenvolvimento
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase("PagueVelozDb"));
        }
        else
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorCodesToAdd: null);

                    npgsqlOptions.CommandTimeout(30);
                }));
        }

        // Repositórios
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Event Bus
        services.AddScoped<IEventBus, InMemoryEventBus>();

        // Background Services
        services.AddHostedService<OutboxProcessor>();

        return services;
    }
}
