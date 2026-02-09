using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Accounts;

public sealed record GetAccountsByClientIdQuery(Guid ClientId) : IRequest<Result<IReadOnlyList<AccountResponse>>>;

public sealed class GetAccountsByClientIdHandler
    : IRequestHandler<GetAccountsByClientIdQuery, Result<IReadOnlyList<AccountResponse>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAccountsByClientIdHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<AccountResponse>>> Handle(
        GetAccountsByClientIdQuery request, CancellationToken cancellationToken)
    {
        var accounts = await _unitOfWork.Accounts.GetByClientIdAsync(request.ClientId, cancellationToken);

        var response = accounts.Select(a => a.ToResponse()).ToList() as IReadOnlyList<AccountResponse>;

        return Result.Success(response);
    }
}
