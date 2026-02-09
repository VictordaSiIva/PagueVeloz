using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Transactions;

public sealed record ProcessReversalCommand(
    Guid AccountId,
    Guid OriginalTransactionId,
    string Description,
    Guid IdempotencyKey) : IRequest<Result<TransactionResponse>>;

public sealed class ProcessReversalHandler : IRequestHandler<ProcessReversalCommand, Result<TransactionResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;

    public ProcessReversalHandler(IUnitOfWork unitOfWork, IEventBus eventBus)
    {
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
    }

    public async Task<Result<TransactionResponse>> Handle(
        ProcessReversalCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var existing = await _unitOfWork.Transactions
                .GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);

            if (existing is not null)
                return Result.Success(existing.ToResponse());

            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var account = await _unitOfWork.Accounts
                .GetByIdWithLockAsync(request.AccountId, cancellationToken);

            if (account is null)
                return Result.Failure<TransactionResponse>("Conta não encontrada.");

            var originalTransaction = await _unitOfWork.Transactions
                .GetByIdAsync(request.OriginalTransactionId, cancellationToken);

            if (originalTransaction is null)
                return Result.Failure<TransactionResponse>("Transação original não encontrada.");

            var transaction = account.ApplyReversal(
                originalTransaction, request.Description, request.IdempotencyKey);

            await _unitOfWork.Transactions.AddAsync(transaction, cancellationToken);
            _unitOfWork.Transactions.Update(originalTransaction);
            _unitOfWork.Accounts.Update(account);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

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
