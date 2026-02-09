using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Accounts;

public sealed record CreateAccountCommand(Guid ClientId, decimal CreditLimit) : IRequest<Result<AccountResponse>>;

public sealed class CreateAccountHandler : IRequestHandler<CreateAccountCommand, Result<AccountResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateAccountHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AccountResponse>> Handle(
        CreateAccountCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var client = await _unitOfWork.Clients.GetByIdAsync(request.ClientId, cancellationToken);

            if (client is null)
                return Result.Failure<AccountResponse>("Cliente não encontrado.");

            var account = client.AddAccount(request.CreditLimit);

            await _unitOfWork.Accounts.AddAsync(account, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(account.ToResponse());
        }
        catch (DomainException ex)
        {
            return Result.Failure<AccountResponse>(ex.Message);
        }
    }
}
