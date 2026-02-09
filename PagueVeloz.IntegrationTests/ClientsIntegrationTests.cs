using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using PagueVeloz.Application.DTOs.Requests;

namespace PagueVeloz.IntegrationTests;

public class ClientsIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ClientsIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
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

    [Fact]
    public async Task CreateClient_WithValidData_ShouldReturn201()
    {
        var cpf = GenerateValidCpf();
        var request = new CreateClientRequest("João Silva", cpf, $"joao{Guid.NewGuid():N}@email.com");

        var response = await _client.PostAsJsonAsync("/api/v1/clients", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateClient_WithInvalidCpf_ShouldReturn422()
    {
        var request = new CreateClientRequest("João Silva", "00000000000", "joao@email.com");

        var response = await _client.PostAsJsonAsync("/api/v1/clients", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreateClient_WithDuplicateCpf_ShouldReturn422()
    {
        var cpf = GenerateValidCpf();
        var request = new CreateClientRequest("João Silva", cpf, $"joao{Guid.NewGuid():N}@email.com");
        await _client.PostAsJsonAsync("/api/v1/clients", request);

        var response = await _client.PostAsJsonAsync("/api/v1/clients",
            new CreateClientRequest("Maria Santos", cpf, $"maria{Guid.NewGuid():N}@email.com"));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task GetClient_WithValidId_ShouldReturn200()
    {
        var cpf = GenerateValidCpf();
        var createRequest = new CreateClientRequest("Maria Santos", cpf, $"maria{Guid.NewGuid():N}@email.com");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/clients", createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created,
            await createResponse.Content.ReadAsStringAsync());

        var createJson = await createResponse.Content.ReadAsStringAsync();
        var createDoc = JsonDocument.Parse(createJson);
        var clientId = createDoc.RootElement.GetProperty("data").GetProperty("id").GetString();

        var response = await _client.GetAsync($"/api/v1/clients/{clientId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetClient_WithInvalidId_ShouldReturn404()
    {
        var response = await _client.GetAsync($"/api/v1/clients/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAllClients_ShouldReturn200WithPagination()
    {
        var response = await _client.GetAsync("/api/v1/clients?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateClient_WithValidData_ShouldReturn200()
    {
        var cpf = GenerateValidCpf();
        var createRequest = new CreateClientRequest("Pedro Alves", cpf, $"pedro{Guid.NewGuid():N}@email.com");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/clients", createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created,
            await createResponse.Content.ReadAsStringAsync());

        var createJson = await createResponse.Content.ReadAsStringAsync();
        var createDoc = JsonDocument.Parse(createJson);
        var clientId = createDoc.RootElement.GetProperty("data").GetProperty("id").GetString();

        var updateRequest = new UpdateClientRequest("Pedro Alves Jr", $"pedro.jr{Guid.NewGuid():N}@email.com");
        var response = await _client.PutAsJsonAsync($"/api/v1/clients/{clientId}", updateRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Pedro Alves Jr");
    }
}
