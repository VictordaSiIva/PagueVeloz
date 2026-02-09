using MediatR;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Domain.Common;

namespace PagueVeloz.Application.UseCases.Clients;

public sealed record CreateClientCommand(
    string Name,
    string Cpf,
    string Email) : IRequest<Result<ClientResponse>>;
