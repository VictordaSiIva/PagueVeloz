using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Transactions;

public sealed record ProcessCreditCommand(
    Guid AccountId,
    decimal Amount,
    string Description,
    Guid IdempotencyKey) : IRequest<Result<TransactionResponse>>;

public sealed class ProcessCreditHandler : IRequestHandler<ProcessCreditCommand, Result<TransactionResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;

    public ProcessCreditHandler(IUnitOfWork unitOfWork, IEventBus eventBus)
    {
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
    }

    public async Task<Result<TransactionResponse>> Handle(
        ProcessCreditCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Verificar idempotência
            var existing = await _unitOfWork.Transactions
                .GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);

            if (existing is not null)
                return Result.Success(existing.ToResponse());

            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var account = await _unitOfWork.Accounts
                .GetByIdWithLockAsync(request.AccountId, cancellationToken);

            if (account is null)
                return Result.Failure<TransactionResponse>("Conta não encontrada.");

            var transaction = account.ApplyCredit(
                request.Amount, request.Description, request.IdempotencyKey);

            await _unitOfWork.Transactions.AddAsync(transaction, cancellationToken);
            _unitOfWork.Accounts.Update(account);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            // Publicar eventos de domínio de forma assíncrona
            foreach (var domainEvent in account.DomainEvents)
            {
                await _eventBus.PublishAsync(domainEvent, cancellationToken);
            }
            account.ClearDomainEvents();

            return Result.Success(transaction.ToResponse());
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return Result.Failure<TransactionResponse>(ex.Message);
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
