using MediatR;
using Microsoft.AspNetCore.Mvc;
using PagueVeloz.Api.Extensions;
using PagueVeloz.Application.DTOs.Requests;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.UseCases.Accounts;

namespace PagueVeloz.Api.Controllers;

/// <summary>
/// Controller responsável pelo gerenciamento de contas financeiras.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class AccountsController : ControllerBase
{
    private readonly IMediator _mediator;

    public AccountsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Cria uma nova conta financeira para um cliente.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AccountResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateAccountCommand(request.ClientId, request.CreditLimit);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<AccountResponse>.Fail(result.Error));

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value!.Id },
            ApiResponse<AccountResponse>.Ok(result.Value));
    }

    /// <summary>
    /// Obtém uma conta pelo seu identificador.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AccountResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetAccountByIdQuery(id), cancellationToken);

        if (result.IsFailure)
            return NotFound(ApiResponse<AccountResponse>.Fail(result.Error));

        return Ok(ApiResponse<AccountResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Lista todas as contas de um cliente.
    /// </summary>
    [HttpGet("client/{clientId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AccountResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByClientId(
        [FromRoute] Guid clientId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetAccountsByClientIdQuery(clientId), cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<AccountResponse>>.Ok(result.Value!));
    }
}
