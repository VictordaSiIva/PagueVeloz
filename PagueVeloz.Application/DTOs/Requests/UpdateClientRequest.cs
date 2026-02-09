namespace PagueVeloz.Application.DTOs.Requests;

public sealed record UpdateClientRequest(
    string Name,
    string Email);
