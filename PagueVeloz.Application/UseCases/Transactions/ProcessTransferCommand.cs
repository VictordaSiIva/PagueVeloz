using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Events;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Transactions;

public sealed record ProcessTransferCommand(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    string Description,
    Guid IdempotencyKey) : IRequest<Result<TransferResponse>>;

public sealed class ProcessTransferHandler : IRequestHandler<ProcessTransferCommand, Result<TransferResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;

    public ProcessTransferHandler(IUnitOfWork unitOfWork, IEventBus eventBus)
    {
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
    }

    public async Task<Result<TransferResponse>> Handle(
        ProcessTransferCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Verificar idempotência
            var existing = await _unitOfWork.Transactions
                .GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);

            if (existing is not null)
            {
                return Result.Success(new TransferResponse(
                    existing.Id, Guid.Empty,
                    request.SourceAccountId, request.DestinationAccountId,
                    request.Amount, existing.CompletedAt ?? DateTime.UtcNow));
            }

            if (request.SourceAccountId == request.DestinationAccountId)
                return Result.Failure<TransferResponse>("Conta de origem e destino devem ser diferentes.");

            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            // Lock ordenado para evitar deadlock
            var firstId = request.SourceAccountId.CompareTo(request.DestinationAccountId) < 0
                ? request.SourceAccountId : request.DestinationAccountId;
            var secondId = request.SourceAccountId.CompareTo(request.DestinationAccountId) < 0
                ? request.DestinationAccountId : request.SourceAccountId;

            var firstAccount = await _unitOfWork.Accounts.GetByIdWithLockAsync(firstId, cancellationToken);
            var secondAccount = await _unitOfWork.Accounts.GetByIdWithLockAsync(secondId, cancellationToken);

            var sourceAccount = firstId == request.SourceAccountId ? firstAccount : secondAccount;
            var destinationAccount = firstId == request.DestinationAccountId ? firstAccount : secondAccount;

            if (sourceAccount is null)
                return Result.Failure<TransferResponse>("Conta de origem não encontrada.");

            if (destinationAccount is null)
                return Result.Failure<TransferResponse>("Conta de destino não encontrada.");

            // Gerar chaves derivadas para idempotência das sub-transações
            var bytes = request.IdempotencyKey.ToByteArray();
            var debitBytes = (byte[])bytes.Clone();
            debitBytes[15] = 0x00;
            var creditBytes = (byte[])bytes.Clone();
            creditBytes[15] = 0x01;
            var debitKey = new Guid(debitBytes);
            var creditKey = new Guid(creditBytes);

            // Débito na conta de origem
            var debitTransaction = sourceAccount.ApplyDebit(
                request.Amount, $"Transferência enviada: {request.Description}", debitKey);

            // Crédito na conta de destino
            var creditTransaction = destinationAccount.ApplyCredit(
                request.Amount, $"Transferência recebida: {request.Description}", creditKey);

            await _unitOfWork.Transactions.AddAsync(debitTransaction, cancellationToken);
            await _unitOfWork.Transactions.AddAsync(creditTransaction, cancellationToken);
            _unitOfWork.Accounts.Update(sourceAccount);
            _unitOfWork.Accounts.Update(destinationAccount);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            // Publicar evento de transferência
            var transferEvent = new TransferCompletedEvent(
                request.SourceAccountId, request.DestinationAccountId,
                request.Amount, debitTransaction.Id, creditTransaction.Id);

            await _eventBus.PublishAsync(transferEvent, cancellationToken);

            // Publicar eventos de domínio das contas
            foreach (var domainEvent in sourceAccount.DomainEvents)
                await _eventBus.PublishAsync(domainEvent, cancellationToken);
            foreach (var domainEvent in destinationAccount.DomainEvents)
                await _eventBus.PublishAsync(domainEvent, cancellationToken);

            sourceAccount.ClearDomainEvents();
            destinationAccount.ClearDomainEvents();

            return Result.Success(new TransferResponse(
                debitTransaction.Id, creditTransaction.Id,
                request.SourceAccountId, request.DestinationAccountId,
                request.Amount, DateTime.UtcNow));
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return Result.Failure<TransferResponse>(ex.Message);
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
