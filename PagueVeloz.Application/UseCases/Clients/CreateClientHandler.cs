using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.Mappings;
using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Interfaces;

namespace PagueVeloz.Application.UseCases.Clients;

public sealed class CreateClientHandler : IRequestHandler<CreateClientCommand, Result<ClientResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateClientHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ClientResponse>> Handle(
        CreateClientCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var cpfExists = await _unitOfWork.Clients.ExistsByCpfAsync(
                request.Cpf.Replace(".", "").Replace("-", ""), cancellationToken);

            if (cpfExists)
                return Result.Failure<ClientResponse>("Já existe um cliente cadastrado com este CPF.");

            var client = Client.Create(request.Name, request.Cpf, request.Email);

            await _unitOfWork.Clients.AddAsync(client, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(client.ToResponse());
        }
        catch (DomainException ex)
        {
            return Result.Failure<ClientResponse>(ex.Message);
        }
    }
}
