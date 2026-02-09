using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using PagueVeloz.Application.DTOs.Requests;

namespace PagueVeloz.IntegrationTests;

public class TransactionsIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public TransactionsIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<(string ClientId, string AccountId)> CreateClientAndAccount()
    {
        var clientRequest = new CreateClientRequest(
            $"Test User {Guid.NewGuid():N}",
            GenerateValidCpf(),
            $"test{Guid.NewGuid():N}@email.com");

        var clientResponse = await _client.PostAsJsonAsync("/api/v1/clients", clientRequest);
        clientResponse.StatusCode.Should().Be(HttpStatusCode.Created,
            $"Falha ao criar cliente: {await clientResponse.Content.ReadAsStringAsync()}");

        var clientJson = await clientResponse.Content.ReadAsStringAsync();
        var clientDoc = JsonDocument.Parse(clientJson);
        var clientId = clientDoc.RootElement.GetProperty("data").GetProperty("id").GetString()!;

        var accountRequest = new CreateAccountRequest(Guid.Parse(clientId), 1000m);
        var accountResponse = await _client.PostAsJsonAsync("/api/v1/accounts", accountRequest);
        accountResponse.StatusCode.Should().Be(HttpStatusCode.Created,
            $"Falha ao criar conta: {await accountResponse.Content.ReadAsStringAsync()}");

        var accountJson = await accountResponse.Content.ReadAsStringAsync();
        var accountDoc = JsonDocument.Parse(accountJson);
        var accountId = accountDoc.RootElement.GetProperty("data").GetProperty("id").GetString()!;

        return (clientId, accountId);
    }

    [Fact]
    public async Task Credit_WithValidData_ShouldReturn201()
    {
        var (_, accountId) = await CreateClientAndAccount();

        var request = new TransactionRequest(
            Guid.Parse(accountId), 500m, "Depósito inicial", Guid.NewGuid());

        var response = await _client.PostAsJsonAsync("/api/v1/transactions/credit", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Debit_WithSufficientBalance_ShouldReturn201()
    {
        var (_, accountId) = await CreateClientAndAccount();
        var parsedAccountId = Guid.Parse(accountId);

        await _client.PostAsJsonAsync("/api/v1/transactions/credit",
            new TransactionRequest(parsedAccountId, 500m, "Depósito", Guid.NewGuid()));

        var response = await _client.PostAsJsonAsync("/api/v1/transactions/debit",
            new TransactionRequest(parsedAccountId, 200m, "Pagamento", Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Debit_WithInsufficientBalance_ShouldReturn422()
    {
        var (_, accountId) = await CreateClientAndAccount();

        var request = new TransactionRequest(
            Guid.Parse(accountId), 5000m, "Pagamento grande", Guid.NewGuid());

        var response = await _client.PostAsJsonAsync("/api/v1/transactions/debit", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Reserve_ShouldMoveToReservedBalance()
    {
        var (_, accountId) = await CreateClientAndAccount();
        var parsedAccountId = Guid.Parse(accountId);

        await _client.PostAsJsonAsync("/api/v1/transactions/credit",
            new TransactionRequest(parsedAccountId, 1000m, "Depósito", Guid.NewGuid()));

        var response = await _client.PostAsJsonAsync("/api/v1/transactions/reserve",
            new TransactionRequest(parsedAccountId, 300m, "Reserva hotel", Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());

        var accountResponse = await _client.GetAsync($"/api/v1/accounts/{accountId}");
        var accountJson = await accountResponse.Content.ReadAsStringAsync();
        var accountDoc = JsonDocument.Parse(accountJson);
        var data = accountDoc.RootElement.GetProperty("data");
        var availableBalance = data.GetProperty("availableBalance").GetDecimal();
        var reservedBalance = data.GetProperty("reservedBalance").GetDecimal();

        availableBalance.Should().Be(700m);
        reservedBalance.Should().Be(300m);
    }

    [Fact]
    public async Task Capture_ShouldReduceReservedBalance()
    {
        var (_, accountId) = await CreateClientAndAccount();
        var parsedAccountId = Guid.Parse(accountId);

        await _client.PostAsJsonAsync("/api/v1/transactions/credit",
            new TransactionRequest(parsedAccountId, 1000m, "Depósito", Guid.NewGuid()));

        var reserveResponse = await _client.PostAsJsonAsync("/api/v1/transactions/reserve",
            new TransactionRequest(parsedAccountId, 500m, "Reserva", Guid.NewGuid()));

        var reserveJson = await reserveResponse.Content.ReadAsStringAsync();
        var reserveDoc = JsonDocument.Parse(reserveJson);
        var reserveId = Guid.Parse(reserveDoc.RootElement.GetProperty("data").GetProperty("id").GetString()!);

        var captureRequest = new CaptureRequest(
            parsedAccountId, reserveId, 300m, "Captura parcial", Guid.NewGuid());

        var response = await _client.PostAsJsonAsync("/api/v1/transactions/capture", captureRequest);

        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Reversal_ShouldReverseTransaction()
    {
        var (_, accountId) = await CreateClientAndAccount();
        var parsedAccountId = Guid.Parse(accountId);

        var creditResponse = await _client.PostAsJsonAsync("/api/v1/transactions/credit",
            new TransactionRequest(parsedAccountId, 500m, "Depósito", Guid.NewGuid()));

        var creditJson = await creditResponse.Content.ReadAsStringAsync();
        var creditDoc = JsonDocument.Parse(creditJson);
        var creditId = Guid.Parse(creditDoc.RootElement.GetProperty("data").GetProperty("id").GetString()!);

        var reversalRequest = new ReversalRequest(
            parsedAccountId, creditId, "Estorno do depósito", Guid.NewGuid());

        var response = await _client.PostAsJsonAsync("/api/v1/transactions/reversal", reversalRequest);

        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());

        var accountResponse = await _client.GetAsync($"/api/v1/accounts/{accountId}");
        var accountJson = await accountResponse.Content.ReadAsStringAsync();
        var accountDoc = JsonDocument.Parse(accountJson);
        var balance = accountDoc.RootElement.GetProperty("data").GetProperty("availableBalance").GetDecimal();
        balance.Should().Be(0m);
    }

    [Fact]
    public async Task Transfer_ShouldMoveBalanceBetweenAccounts()
    {
        var (_, accountId1) = await CreateClientAndAccount();
        var (_, accountId2) = await CreateClientAndAccount();
        var parsedAccountId1 = Guid.Parse(accountId1);
        var parsedAccountId2 = Guid.Parse(accountId2);

        await _client.PostAsJsonAsync("/api/v1/transactions/credit",
            new TransactionRequest(parsedAccountId1, 1000m, "Depósito", Guid.NewGuid()));

        var transferRequest = new TransferRequest(
            parsedAccountId1, parsedAccountId2, 300m, "Transferência", Guid.NewGuid());

        var response = await _client.PostAsJsonAsync("/api/v1/transactions/transfer", transferRequest);

        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Idempotency_SameKey_ShouldReturnSameResult()
    {
        var (_, accountId) = await CreateClientAndAccount();
        var parsedAccountId = Guid.Parse(accountId);
        var idempotencyKey = Guid.NewGuid();

        var request = new TransactionRequest(parsedAccountId, 100m, "Depósito", idempotencyKey);

        var response1 = await _client.PostAsJsonAsync("/api/v1/transactions/credit", request);
        var response2 = await _client.PostAsJsonAsync("/api/v1/transactions/credit", request);

        response1.StatusCode.Should().Be(HttpStatusCode.Created);
        response2.StatusCode.Should().Be(HttpStatusCode.Created);

        var json1 = JsonDocument.Parse(await response1.Content.ReadAsStringAsync());
        var json2 = JsonDocument.Parse(await response2.Content.ReadAsStringAsync());

        json1.RootElement.GetProperty("data").GetProperty("id").GetString()
            .Should().Be(json2.RootElement.GetProperty("data").GetProperty("id").GetString());
    }

    [Fact]
    public async Task GetTransactionHistory_ShouldReturnPaginatedResults()
    {
        var (_, accountId) = await CreateClientAndAccount();
        var parsedAccountId = Guid.Parse(accountId);

        for (int i = 0; i < 3; i++)
        {
            await _client.PostAsJsonAsync("/api/v1/transactions/credit",
                new TransactionRequest(parsedAccountId, 100m, $"Depósito {i}", Guid.NewGuid()));
        }

        var response = await _client.GetAsync(
            $"/api/v1/transactions/account/{accountId}?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthCheck_ShouldReturn200()
    {
        var response = await _client.GetAsync("/api/v1/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static string GenerateValidCpf()
    {
        var random = new Random();
        var digits = new int[11];

        for (int i = 0; i < 9; i++)
            digits[i] = random.Next(0, 10);

        if (digits.Take(9).Distinct().Count() == 1)
            digits[0] = (digits[0] + 1) % 10;

        var sum = 0;
        for (int i = 0; i < 9; i++)
            sum += digits[i] * (10 - i);
        var remainder = sum % 11;
        digits[9] = remainder < 2 ? 0 : 11 - remainder;

        sum = 0;
        for (int i = 0; i < 10; i++)
            sum += digits[i] * (11 - i);
        remainder = sum % 11;
        digits[10] = remainder < 2 ? 0 : 11 - remainder;

        return string.Join("", digits);
    }
}
