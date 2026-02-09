using MediatR;
using Microsoft.AspNetCore.Mvc;
using PagueVeloz.Api.Extensions;
using PagueVeloz.Application.DTOs.Requests;
using PagueVeloz.Application.DTOs.Responses;
using PagueVeloz.Application.UseCases.Transactions;

namespace PagueVeloz.Api.Controllers;

/// <summary>
/// Controller responsável pelo processamento de transações financeiras.
/// Suporta: Crédito, Débito, Reserva, Captura, Estorno e Transferência.
/// Todas as operações são idempotentes via IdempotencyKey.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class TransactionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TransactionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Processa uma operação de crédito (entrada de valor na conta).
    /// </summary>
    [HttpPost("credit")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Credit(
        [FromBody] TransactionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessCreditCommand(
            request.AccountId, request.Amount,
            request.Description, request.IdempotencyKey);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<TransactionResponse>.Fail(result.Error));

        return CreatedAtAction(
            nameof(GetByAccountId),
            new { accountId = request.AccountId },
            ApiResponse<TransactionResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Processa uma operação de débito (saída de valor da conta).
    /// Considera saldo disponível + limite de crédito.
    /// </summary>
    [HttpPost("debit")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Debit(
        [FromBody] TransactionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessDebitCommand(
            request.AccountId, request.Amount,
            request.Description, request.IdempotencyKey);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<TransactionResponse>.Fail(result.Error));

        return CreatedAtAction(
            nameof(GetByAccountId),
            new { accountId = request.AccountId },
            ApiResponse<TransactionResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Processa uma reserva de valor (pré-autorização).
    /// O valor é movido do saldo disponível para o saldo reservado.
    /// </summary>
    [HttpPost("reserve")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Reserve(
        [FromBody] TransactionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessReserveCommand(
            request.AccountId, request.Amount,
            request.Description, request.IdempotencyKey);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<TransactionResponse>.Fail(result.Error));

        return CreatedAtAction(
            nameof(GetByAccountId),
            new { accountId = request.AccountId },
            ApiResponse<TransactionResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Captura um valor previamente reservado.
    /// O valor é removido do saldo reservado, efetivando a operação.
    /// </summary>
    [HttpPost("capture")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Capture(
        [FromBody] CaptureRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessCaptureCommand(
            request.AccountId, request.OriginalTransactionId,
            request.Amount, request.Description, request.IdempotencyKey);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<TransactionResponse>.Fail(result.Error));

        return CreatedAtAction(
            nameof(GetByAccountId),
            new { accountId = request.AccountId },
            ApiResponse<TransactionResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Estorna uma transação previamente completada.
    /// Reverte os efeitos financeiros da transação original.
    /// </summary>
    [HttpPost("reversal")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Reversal(
        [FromBody] ReversalRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessReversalCommand(
            request.AccountId, request.OriginalTransactionId,
            request.Description, request.IdempotencyKey);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<TransactionResponse>.Fail(result.Error));

        return CreatedAtAction(
            nameof(GetByAccountId),
            new { accountId = request.AccountId },
            ApiResponse<TransactionResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Realiza uma transferência entre duas contas.
    /// Operação atômica: débito na origem e crédito no destino.
    /// Utiliza lock ordenado para evitar deadlocks.
    /// </summary>
    [HttpPost("transfer")]
    [ProducesResponseType(typeof(ApiResponse<TransferResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Transfer(
        [FromBody] TransferRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessTransferCommand(
            request.SourceAccountId, request.DestinationAccountId,
            request.Amount, request.Description, request.IdempotencyKey);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return UnprocessableEntity(ApiResponse<TransferResponse>.Fail(result.Error));

        return Created(string.Empty, ApiResponse<TransferResponse>.Ok(result.Value!));
    }

    /// <summary>
    /// Lista o histórico de transações de uma conta com paginação.
    /// </summary>
    [HttpGet("account/{accountId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<TransactionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByAccountId(
        [FromRoute] Guid accountId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetTransactionsByAccountIdQuery(accountId, page, pageSize), cancellationToken);

        return Ok(ApiResponse<PagedResponse<TransactionResponse>>.Ok(result.Value!));
    }
}
