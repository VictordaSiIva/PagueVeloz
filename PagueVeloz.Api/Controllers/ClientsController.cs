using MediatR;
using Microsoft.AspNetCore.Mvc;
using PagueVeloz.Api.Extensions;
using PagueVeloz.Application.DTOs.Requests;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.UseCases.Clients;

namespace PagueVeloz.Api.Controllers;

/// <summary>
/// Controller responsável pelo gerenciamento de clientes.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class ClientsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ClientsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Cria um novo cliente na plataforma.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ClientResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateClientRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateClientCommand(request.Name, request.Cpf, request.Email);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<ClientResponse>.Fail(result.Error));

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value!.Id },
            ApiResponse<ClientResponse>.Ok(result.Value));
    }

    /// <summary>
    /// Obtém um cliente pelo seu identificador.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ClientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetClientByIdQuery(id), cancellationToken);

        if (result.IsFailure)
            return NotFound(ApiResponse<ClientResponse>.Fail(result.Error));

        return Ok(ApiResponse<ClientResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Lista todos os clientes com paginação.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<ClientResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetAllClientsQuery(page, pageSize), cancellationToken);

        return Ok(ApiResponse<PagedResponse<ClientResponse>>.Ok(result.Value!));
    }

    /// <summary>
    /// Atualiza os dados de um cliente existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ClientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateClientRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateClientCommand(id, request.Name, request.Email);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return result.Error.Contains("não encontrado")
                ? NotFound(ApiResponse<ClientResponse>.Fail(result.Error))
                : UnprocessableEntity(ApiResponse<ClientResponse>.Fail(result.Error));

        return Ok(ApiResponse<ClientResponse>.Ok(result.Value!));
    }
}
