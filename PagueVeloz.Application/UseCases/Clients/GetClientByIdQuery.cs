using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Clients;

public sealed record GetClientByIdQuery(Guid Id) : IRequest<Result<ClientResponse>>;

public sealed class GetClientByIdHandler : IRequestHandler<GetClientByIdQuery, Result<ClientResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetClientByIdHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ClientResponse>> Handle(
        GetClientByIdQuery request, CancellationToken cancellationToken)
    {
        var client = await _unitOfWork.Clients.GetByIdAsync(request.Id, cancellationToken);

        if (client is null)
            return Result.Failure<ClientResponse>("Cliente não encontrado.");

        return Result.Success(client.ToResponse());
    }
}
