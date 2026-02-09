using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Transactions;

public sealed record GetTransactionsByAccountIdQuery(
    Guid AccountId, int Page = 1, int PageSize = 20) : IRequest<Result<PagedResponse<TransactionResponse>>>;

public sealed class GetTransactionsByAccountIdHandler
    : IRequestHandler<GetTransactionsByAccountIdQuery, Result<PagedResponse<TransactionResponse>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetTransactionsByAccountIdHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PagedResponse<TransactionResponse>>> Handle(
        GetTransactionsByAccountIdQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _unitOfWork.Transactions
            .GetByAccountIdAsync(request.AccountId, request.Page, request.PageSize, cancellationToken);

        var totalCount = await _unitOfWork.Transactions
            .GetTotalCountByAccountIdAsync(request.AccountId, cancellationToken);

        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        var response = new PagedResponse<TransactionResponse>(
            transactions.Select(t => t.ToResponse()).ToList(),
            totalCount,
            request.Page,
            request.PageSize,
            totalPages);

        return Result.Success(response);
    }
}
