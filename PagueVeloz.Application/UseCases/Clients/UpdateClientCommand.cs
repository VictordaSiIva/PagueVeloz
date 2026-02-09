using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Clients;

public sealed record UpdateClientCommand(Guid Id, string Name, string Email) : IRequest<Result<ClientResponse>>;

public sealed class UpdateClientHandler : IRequestHandler<UpdateClientCommand, Result<ClientResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateClientHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ClientResponse>> Handle(
        UpdateClientCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var client = await _unitOfWork.Clients.GetByIdAsync(request.Id, cancellationToken);

            if (client is null)
                return Result.Failure<ClientResponse>("Cliente não encontrado.");

            client.Update(request.Name, request.Email);
            _unitOfWork.Clients.Update(client);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(client.ToResponse());
        }
        catch (DomainException ex)
        {
            return Result.Failure<ClientResponse>(ex.Message);
        }
    }
}
