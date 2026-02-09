using FluentValidation;
using PagueVeloz.Application.DTOs.Requests;

namespace PagueVeloz.Application.Validators;

public sealed class TransactionRequestValidator : AbstractValidator<TransactionRequest>
{
    public TransactionRequestValidator()
    {
        RuleFor(x => x.AccountId)
            .NotEmpty().WithMessage("ID da conta é obrigatório.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Valor deve ser maior que zero.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Descrição é obrigatória.")
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres.");

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty().WithMessage("Chave de idempotência é obrigatória.");
    }
}

public sealed class CaptureRequestValidator : AbstractValidator<CaptureRequest>
{
    public CaptureRequestValidator()
    {
        RuleFor(x => x.AccountId)
            .NotEmpty().WithMessage("ID da conta é obrigatório.");

        RuleFor(x => x.OriginalTransactionId)
            .NotEmpty().WithMessage("ID da transação original é obrigatório.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Valor deve ser maior que zero.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Descrição é obrigatória.");

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty().WithMessage("Chave de idempotência é obrigatória.");
    }
}

public sealed class ReversalRequestValidator : AbstractValidator<ReversalRequest>
{
    public ReversalRequestValidator()
    {
        RuleFor(x => x.AccountId)
            .NotEmpty().WithMessage("ID da conta é obrigatório.");

        RuleFor(x => x.OriginalTransactionId)
            .NotEmpty().WithMessage("ID da transação original é obrigatório.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Descrição é obrigatória.");

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty().WithMessage("Chave de idempotência é obrigatória.");
    }
}

public sealed class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(x => x.SourceAccountId)
            .NotEmpty().WithMessage("ID da conta de origem é obrigatório.");

        RuleFor(x => x.DestinationAccountId)
            .NotEmpty().WithMessage("ID da conta de destino é obrigatório.")
            .NotEqual(x => x.SourceAccountId)
            .WithMessage("Conta de destino deve ser diferente da conta de origem.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Valor deve ser maior que zero.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Descrição é obrigatória.");

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty().WithMessage("Chave de idempotência é obrigatória.");
    }
}

public sealed class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("ID do cliente é obrigatório.");

        RuleFor(x => x.CreditLimit)
            .GreaterThanOrEqualTo(0).WithMessage("Limite de crédito não pode ser negativo.");
    }
}
