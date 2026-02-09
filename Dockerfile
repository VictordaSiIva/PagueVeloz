# ==============================================================================
# PagueVeloz Transaction Platform - Dockerfile Multi-Stage
# Build otimizado para produção com imagem mínima
# ==============================================================================

# ---- Stage 1: Restore ----
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS restore
WORKDIR /src

# Copiar apenas os arquivos de projeto para cache de restore
COPY PagueVeloz.TransactionPlatform.sln ./
COPY PagueVeloz.Domain/PagueVeloz.Domain.csproj PagueVeloz.Domain/
COPY PagueVeloz.Application/PagueVeloz.Application.csproj PagueVeloz.Application/
COPY PagueVeloz.Infrastructure/PagueVeloz.Infrastructure.csproj PagueVeloz.Infrastructure/
COPY PagueVeloz.Api/PagueVeloz.Api.csproj PagueVeloz.Api/
COPY PagueVeloz.UnitTests/PagueVeloz.UnitTests.csproj PagueVeloz.UnitTests/
COPY PagueVeloz.IntegrationTests/PagueVeloz.IntegrationTests.csproj PagueVeloz.IntegrationTests/

RUN dotnet restore

# ---- Stage 2: Build ----
FROM restore AS build
COPY . .
RUN dotnet build -c Release --no-restore

# ---- Stage 3: Test ----
FROM build AS test
RUN dotnet test PagueVeloz.UnitTests -c Release --no-build --verbosity normal

# ---- Stage 4: Publish ----
FROM build AS publish
RUN dotnet publish PagueVeloz.Api -c Release --no-build -o /app/publish \
    /p:UseAppHost=false

# ---- Stage 5: Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime

# Configurações de segurança
RUN addgroup -S appgroup && adduser -S appuser -G appgroup

WORKDIR /app

# Copiar artefatos publicados
COPY --from=publish /app/publish .

# Configurar variáveis de ambiente
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true
ENV DOTNET_EnableDiagnostics=0

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://localhost:8080/health || exit 1

# Expor porta
EXPOSE 8080

# Executar como usuário não-root
USER appuser

ENTRYPOINT ["dotnet", "PagueVeloz.Api.dll"]
