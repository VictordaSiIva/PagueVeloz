using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PagueVeloz.Api.Middleware;
using PagueVeloz.Application;
using PagueVeloz.Infrastructure;
using PagueVeloz.Infrastructure.Data;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// ========== Serilog ==========
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "PagueVeloz.TransactionPlatform")
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

builder.Host.UseSerilog();

// ========== Services ==========
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PagueVeloz - Transaction Platform API",
        Version = "v1",
        Description = "API para processamento de transações financeiras. " +
                      "Suporta operações de crédito, débito, reserva, captura, estorno e transferência " +
                      "com controle de concorrência, idempotência e resiliência a falhas.",
        Contact = new OpenApiContact
        {
            Name = "PagueVeloz Engineering",
            Url = new Uri("https://pagueveloz.com.br")
        }
    });

    var xmlFiles = Directory.GetFiles(AppContext.BaseDirectory, "*.xml", SearchOption.TopDirectoryOnly);
    foreach (var xmlFile in xmlFiles)
    {
        options.IncludeXmlComments(xmlFile);
    }
});

builder.Services.AddHealthChecks();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ========== Middleware Pipeline ==========
app.UseMiddleware<PerformanceMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "PagueVeloz Transaction Platform v1");
    options.RoutePrefix = string.Empty;
});

app.UseCors("AllowAll");
app.MapControllers();
app.MapHealthChecks("/health");

// ========== Database Initialization ==========
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (dbContext.Database.IsInMemory())
    {
        await dbContext.Database.EnsureCreatedAsync();
        Log.Information("Banco de dados InMemory inicializado com sucesso.");
    }
    else
    {
        await dbContext.Database.MigrateAsync();
        Log.Information("Migrações do banco de dados aplicadas com sucesso.");
    }
}

Log.Information("PagueVeloz Transaction Platform iniciada com sucesso.");

app.Run();

// Necessário para testes de integração com WebApplicationFactory
namespace PagueVeloz.Api
{
    public partial class Program { }
}
