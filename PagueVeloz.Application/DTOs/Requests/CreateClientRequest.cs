namespace PagueVeloz.Application.DTOs.Requests;

public sealed record CreateClientRequest(
    string Name,
    string Cpf,
    string Email);
