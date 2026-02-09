using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Clients;

public sealed record GetAllClientsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResponse<ClientResponse>>>;

public sealed class GetAllClientsHandler : IRequestHandler<GetAllClientsQuery, Result<PagedResponse<ClientResponse>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllClientsHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PagedResponse<ClientResponse>>> Handle(
        GetAllClientsQuery request, CancellationToken cancellationToken)
    {
        var clients = await _unitOfWork.Clients.GetAllAsync(request.Page, request.PageSize, cancellationToken);
        var totalCount = await _unitOfWork.Clients.GetTotalCountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        var response = new PagedResponse<ClientResponse>(
            clients.Select(c => c.ToResponse()).ToList(),
            totalCount,
            request.Page,
            request.PageSize,
            totalPages);

        return Result.Success(response);
    }
}
