using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Accounts;

public sealed record GetAccountByIdQuery(Guid Id) : IRequest<Result<AccountResponse>>;

public sealed class GetAccountByIdHandler : IRequestHandler<GetAccountByIdQuery, Result<AccountResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAccountByIdHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AccountResponse>> Handle(
        GetAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var account = await _unitOfWork.Accounts.GetByIdAsync(request.Id, cancellationToken);

        if (account is null)
            return Result.Failure<AccountResponse>("Conta não encontrada.");

        return Result.Success(account.ToResponse());
    }
}
