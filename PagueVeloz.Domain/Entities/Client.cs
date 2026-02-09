using PagueVeloz.Domain.Common;
using PagueVeloz.Domain.Enums;
using PagueVeloz.Domain.Events;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Domain.Entities;

/// <summary>
/// Aggregate Root que representa um cliente da plataforma.
/// Um cliente pode possuir múltiplas contas financeiras.
/// </summary>
public class Client : Entity
{
    private readonly List<Account> _accounts = [];

    public string Name { get; private set; } = string.Empty;
    public Cpf Cpf { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<Account> Accounts => _accounts.AsReadOnly();

    private Client() { }

    private Client(string name, Cpf cpf, Email email) : base()
    {
        Name = name;
        Cpf = cpf;
        Email = email;
        IsActive = true;

        AddDomainEvent(new ClientCreatedEvent(Id, name, cpf.Value));
    }

    public static Client Create(string name, string cpf, string email)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nome do cliente não pode ser vazio.");

        if (name.Length < 3)
            throw new DomainException("Nome do cliente deve ter pelo menos 3 caracteres.");

        return new Client(name.Trim(), Cpf.Create(cpf), Email.Create(email));
    }

    public void Update(string name, string email)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nome do cliente não pode ser vazio.");

        Name = name.Trim();
        Email = Email.Create(email);
        SetUpdatedAt();
    }

    public Account AddAccount(decimal creditLimit)
    {
        if (!IsActive)
            throw new DomainException("Não é possível criar conta para um cliente inativo.");

        var account = Account.Create(Id, creditLimit);
        _accounts.Add(account);

        AddDomainEvent(new AccountCreatedEvent(account.Id, Id, creditLimit));

        return account;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("Cliente já está inativo.");

        var activeAccounts = _accounts.Where(a => a.Status == AccountStatus.Active).ToList();
        foreach (var account in activeAccounts)
        {
            account.Deactivate();
        }

        IsActive = false;
        SetUpdatedAt();
    }

    public void Activate()
    {
        if (IsActive)
            throw new DomainException("Cliente já está ativo.");

        IsActive = true;
        SetUpdatedAt();
    }
}
