# PagueVeloz — Transaction Platform API

> Plataforma de processamento de transações financeiras de alta performance, construída com **.NET 9**, **Clean Architecture** e **Domain-Driven Design (DDD)**.

---

## Sumário

- [Visão Geral](#visão-geral)
- [Arquitetura](#arquitetura)
- [Tecnologias](#tecnologias)
- [Funcionalidades](#funcionalidades)
- [Pré-requisitos](#pré-requisitos)
- [Como Executar](#como-executar)
- [Endpoints da API](#endpoints-da-api)
- [Testes](#testes)
- [Decisões Técnicas](#decisões-técnicas)
- [Observabilidade](#observabilidade)
- [Estrutura do Projeto](#estrutura-do-projeto)

---

## Visão Geral

A **PagueVeloz Transaction Platform** é uma API RESTful para gerenciamento de transações financeiras que suporta operações de **crédito**, **débito**, **reserva (pré-autorização)**, **captura**, **estorno** e **transferência entre contas**, com controle rigoroso de **concorrência**, **idempotência** e **resiliência a falhas**.

### Destaques

| Aspecto | Implementação |
|---|---|
| **Arquitetura** | Clean Architecture + DDD com separação rigorosa de camadas |
| **Domínio Rico** | Entidades, Value Objects, Domain Events, Aggregate Roots |
| **Concorrência** | Pessimistic Locking (SELECT FOR UPDATE) + Concurrency Token |
| **Idempotência** | Chave de idempotência em todas as operações transacionais |
| **Resiliência** | Event Bus com retry + backoff exponencial (Polly) |
| **Observabilidade** | Serilog + Seq + Prometheus + Grafana |
| **Testes** | 70 testes unitários + 17 testes de integração (87 total) |
| **Containerização** | Docker multi-stage + docker-compose com stack completa |

---

## Arquitetura

```
┌──────────────────────────────────────────────────────────────┐
│                      PagueVeloz.Api                          │
│  Controllers │ Middleware │ Swagger │ Health Checks          │
├──────────────────────────────────────────────────────────────┤
│                   PagueVeloz.Application                     │
│  Use Cases (CQRS) │ DTOs │ Validators │ Mappings            │
├──────────────────────────────────────────────────────────────┤
│                   PagueVeloz.Domain                          │
│  Entities │ Value Objects │ Events │ Interfaces │ Enums      │
├──────────────────────────────────────────────────────────────┤
│                 PagueVeloz.Infrastructure                    │
│  EF Core │ Repositories │ UoW │ Event Bus │ Outbox Pattern  │
└──────────────────────────────────────────────────────────────┘
```

### Princípios Aplicados

- **SOLID** — Responsabilidade única, inversão de dependência, segregação de interfaces
- **DDD** — Aggregates, Value Objects, Domain Events, Ubiquitous Language
- **CQRS** — Separação de Commands e Queries via MediatR
- **Result Pattern** — Tratamento funcional de erros sem exceções de controle de fluxo
- **Outbox Pattern** — Garantia de entrega de eventos com persistência transacional
- **Repository + Unit of Work** — Abstração de persistência com transações coordenadas

---

## Tecnologias

| Categoria | Tecnologia | Versão |
|---|---|---|
| Runtime | .NET | 9.0 |
| ORM | Entity Framework Core | 9.0 |
| Banco de Dados | PostgreSQL | 16 |
| Mediator | MediatR | 12.x |
| Validação | FluentValidation | 11.x |
| Resiliência | Polly | 8.x |
| Logging | Serilog + Seq | Latest |
| Documentação | Swagger / Swashbuckle | Latest |
| Testes | xUnit + FluentAssertions + Moq | Latest |
| Containerização | Docker + Docker Compose | Latest |
| Métricas | Prometheus + Grafana | Latest |

---

## Funcionalidades

### Operações Financeiras

| Operação | Descrição | Endpoint |
|---|---|---|
| **Crédito** | Adiciona valor ao saldo disponível da conta | `POST /api/v1/transactions/credit` |
| **Débito** | Remove valor considerando saldo + limite de crédito | `POST /api/v1/transactions/debit` |
| **Reserva** | Pré-autorização: move valor para saldo reservado | `POST /api/v1/transactions/reserve` |
| **Captura** | Efetiva valor previamente reservado | `POST /api/v1/transactions/capture` |
| **Estorno** | Reverte qualquer transação completada | `POST /api/v1/transactions/reversal` |
| **Transferência** | Operação atômica entre duas contas (lock ordenado) | `POST /api/v1/transactions/transfer` |

### Gerenciamento

| Recurso | Operações |
|---|---|
| **Clientes** | CRUD completo com validação de CPF e e-mail |
| **Contas** | Criação, consulta, ativação/desativação |
| **Transações** | Histórico paginado por conta |

### Controles Transacionais

- **Idempotência**: Todas as operações financeiras recebem uma `IdempotencyKey` (UUID). Requisições duplicadas retornam o resultado original sem reprocessar.
- **Concorrência Pessimista**: `SELECT ... FOR UPDATE` no PostgreSQL para lock de conta durante operações.
- **Lock Ordenado**: Transferências adquirem locks em ordem determinística de ID para evitar deadlocks.
- **Saldo Operacional**: Débitos consideram `SaldoDisponível + LimiteDeCrédito - SaldoReservado`.

---

## Pré-requisitos

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Docker](https://www.docker.com/) e [Docker Compose](https://docs.docker.com/compose/)

---

## Como Executar

### Opção 1: Docker Compose (Recomendado)

```bash
# Subir toda a stack (API + PostgreSQL + Observabilidade)
docker-compose up -d --build

# A API estará disponível em:
# http://localhost:8080 (Swagger UI)
```

### Opção 2: Desenvolvimento Local

```bash
# 1. Subir apenas o PostgreSQL
docker-compose -f docker-compose.dev.yml up -d

# 2. Executar a API
cd PagueVeloz.Api
dotnet run

# A API estará disponível em:
# http://localhost:5000 (Swagger UI)
```

### Opção 3: InMemory (Sem Docker)

```bash
# Sem configurar connection string, a API usa banco InMemory automaticamente
cd PagueVeloz.Api
dotnet run

# Ideal para testes rápidos e demonstração
```

---

## Endpoints da API

### Clientes

```http
POST   /api/v1/clients              # Criar cliente
GET    /api/v1/clients               # Listar clientes (paginado)
GET    /api/v1/clients/{id}          # Obter cliente por ID
PUT    /api/v1/clients/{id}          # Atualizar cliente
```

### Contas

```http
POST   /api/v1/accounts              # Criar conta
GET    /api/v1/accounts/{id}         # Obter conta por ID
GET    /api/v1/accounts/client/{id}  # Listar contas do cliente
```

### Transações

```http
POST   /api/v1/transactions/credit    # Crédito
POST   /api/v1/transactions/debit     # Débito
POST   /api/v1/transactions/reserve   # Reserva (pré-autorização)
POST   /api/v1/transactions/capture   # Captura
POST   /api/v1/transactions/reversal  # Estorno
POST   /api/v1/transactions/transfer  # Transferência
GET    /api/v1/transactions/account/{accountId}  # Histórico
```

### Exemplos de Requisição

**Criar Cliente:**
```json
POST /api/v1/clients
{
  "name": "João Silva",
  "cpf": "52998224725",
  "email": "joao@email.com"
}
```

**Criar Conta:**
```json
POST /api/v1/accounts
{
  "clientId": "guid-do-cliente",
  "creditLimit": 1000.00
}
```

**Crédito:**
```json
POST /api/v1/transactions/credit
{
  "accountId": "guid-da-conta",
  "amount": 500.00,
  "description": "Depósito inicial",
  "idempotencyKey": "guid-único"
}
```

**Transferência:**
```json
POST /api/v1/transactions/transfer
{
  "sourceAccountId": "guid-conta-origem",
  "destinationAccountId": "guid-conta-destino",
  "amount": 200.00,
  "description": "Transferência entre contas",
  "idempotencyKey": "guid-único"
}
```

---

## Testes

```bash
# Executar todos os testes
dotnet test

# Apenas testes unitários (70 testes)
dotnet test PagueVeloz.UnitTests

# Apenas testes de integração (17 testes)
dotnet test PagueVeloz.IntegrationTests

# Com cobertura detalhada
dotnet test --verbosity normal
```

### Cobertura de Testes

| Camada | Testes | Cobertura |
|---|---|---|
| **Domain — Value Objects** | Money, Cpf, Email | Criação, validação, igualdade, formatação |
| **Domain — Entities** | Client, Account, Transaction | Todas as operações financeiras e regras de negócio |
| **Domain — Result Pattern** | Result, Result&lt;T&gt; | Success, Failure, genérico e não-genérico |
| **API — Clients** | CRUD completo | Criação, leitura, atualização, duplicidade, 404 |
| **API — Transactions** | Todas as operações | Crédito, débito, reserva, captura, estorno, transferência |
| **API — Idempotência** | Chave duplicada | Mesma chave retorna mesmo resultado |
| **API — Health** | Health check | Endpoint de saúde |

---

## Decisões Técnicas

### Por que Clean Architecture?

A separação em camadas com dependência unidirecional (Domain → Application → Infrastructure → API) garante que o **domínio permanece puro**, sem acoplamento a frameworks ou infraestrutura. Isso facilita testes, manutenção e evolução do sistema.

### Por que Result Pattern ao invés de Exceptions?

Exceções de domínio são usadas apenas para invariantes verdadeiramente excepcionais. Para fluxos de negócio esperados (saldo insuficiente, cliente não encontrado), o `Result<T>` oferece tratamento **explícito e tipado**, evitando o custo de performance de exceções e tornando o código mais previsível.

### Por que Pessimistic Locking?

Em operações financeiras, a **consistência é mais importante que a performance**. O `SELECT ... FOR UPDATE` garante que apenas uma transação por vez modifica o saldo de uma conta, eliminando race conditions. Para transferências, o lock é adquirido em **ordem determinística de ID** para prevenir deadlocks.

### Por que Outbox Pattern?

O Outbox Pattern garante que eventos de domínio são persistidos na mesma transação que a operação de negócio. Um `BackgroundService` processa a fila de eventos com retry e backoff exponencial, garantindo **entrega eventual** mesmo em caso de falhas temporárias.

### Por que Value Objects para Money, CPF e Email?

Value Objects encapsulam **validação e comportamento** junto ao dado, eliminando primitivas anêmicas. `Money` garante aritmética segura com 2 casas decimais; `Cpf` valida algoritmo de dígitos verificadores; `Email` normaliza e valida formato.

### Saldo Operacional com Limite de Crédito

O saldo disponível pode ficar negativo quando coberto pelo limite de crédito. A fórmula `SaldoOperacional = SaldoDisponível + LimiteDeCrédito - SaldoReservado` determina o valor máximo para débitos e reservas, simulando o comportamento real de contas bancárias.

---

## Observabilidade

| Serviço | URL | Descrição |
|---|---|---|
| **Swagger UI** | http://localhost:8080 | Documentação interativa da API |
| **Seq** | http://localhost:8081 | Logs centralizados e estruturados |
| **Prometheus** | http://localhost:9090 | Métricas da aplicação |
| **Grafana** | http://localhost:3000 | Dashboards de monitoramento |
| **pgAdmin** | http://localhost:5050 | Administração do PostgreSQL |

### Métricas de Performance

Cada requisição inclui headers de diagnóstico:

```
X-Request-Id: a1b2c3d4
X-Response-Time-Ms: 12
```

Requisições lentas são automaticamente logadas com níveis de severidade:
- `> 5s` → **Error**
- `> 2s` → **Warning**
- `≤ 2s` → **Information**

---

## Estrutura do Projeto

```
PagueVeloz.TransactionPlatform/
├── PagueVeloz.Domain/              # Camada de Domínio (sem dependências)
│   ├── Common/                     # Entity, ValueObject, DomainEvent, Result
│   ├── Entities/                   # Client, Account, Transaction, OutboxMessage
│   ├── Enums/                      # AccountStatus, TransactionType, TransactionStatus
│   ├── Events/                     # Domain Events
│   ├── Exceptions/                 # DomainException
│   ├── Interfaces/                 # Contratos de repositório e serviços
│   └── ValueObjects/               # Money, Cpf, Email
│
├── PagueVeloz.Application/         # Camada de Aplicação (Use Cases)
│   ├── Common/                     # ValidationBehavior (MediatR Pipeline)
│   ├── DTOs/                       # Requests e Responses
│   ├── Mappings/                   # Extension methods de mapeamento
│   ├── UseCases/                   # Commands, Queries e Handlers
│   └── Validators/                 # FluentValidation
│
├── PagueVeloz.Infrastructure/      # Camada de Infraestrutura
│   ├── Data/                       # DbContext, Configurations, Repositories, UoW
│   └── EventBus/                   # InMemoryEventBus, OutboxProcessor
│
├── PagueVeloz.Api/                 # Camada de Apresentação
│   ├── Controllers/                # REST Controllers
│   ├── Extensions/                 # ApiResponse wrapper
│   └── Middleware/                 # Exception Handler, Performance Metrics
│
├── PagueVeloz.UnitTests/           # 70 testes unitários
│   └── Domain/                     # Testes de entidades, VOs e Result
│
├── PagueVeloz.IntegrationTests/    # 17 testes de integração
│   ├── CustomWebApplicationFactory # Setup com InMemory DB
│   ├── ClientsIntegrationTests     # Testes E2E de clientes
│   └── TransactionsIntegrationTests # Testes E2E de transações
│
├── docker/                         # Configurações de infraestrutura
│   └── prometheus/                 # prometheus.yml
│
├── Dockerfile                      # Multi-stage build otimizado
├── docker-compose.yml              # Stack completa (produção)
├── docker-compose.dev.yml          # Apenas PostgreSQL (desenvolvimento)
└── README.md                       # Este arquivo
```

---

## Autor

Desenvolvido como parte do Desafio Técnico .NET da **PagueVeloz**.

---

## Licença

Este projeto é de uso exclusivo para avaliação técnica.
