# Gestão de Colaboradores

Sistema de gestão de colaboradores.

| Parte | Pasta | Stack |
|---|---|---|
| Backend | [`GestaoColaboradores.Api/`](GestaoColaboradores.Api/) | .NET 10, Minimal APIs, EF Core, PostgreSQL, Serilog, OpenAPI/Swagger UI |
| Testes | [`tests/GestaoColaboradores.Api.IntegrationTests/`](tests/GestaoColaboradores.Api.IntegrationTests/) | xUnit, WebApplicationFactory, Testcontainers (PostgreSQL) |
| Frontend | [`gestaocolaboradores-webapp/`](gestaocolaboradores-webapp/) | React 19, TypeScript, Vite, Tailwind 4 |

Regras de arquitetura: [backend](.codex/arquitetura-backend.md) e [frontend](.codex/arquitetura-frontend.mdc).

## Executar localmente

1. PostgreSQL: copie `.env.example` para `.env`, defina a senha e suba o banco.

   ```bash
   docker compose up -d
   ```

2. API: copie `GestaoColaboradores.Api/appsettings.Development.example.json` para `appsettings.Development.json` (ignorado pelo Git) e ajuste a senha. As migrations são aplicadas na inicialização.

   ```bash
   dotnet tool restore
   dotnet run --project GestaoColaboradores.Api
   ```

   Swagger UI: http://localhost:5080/swagger · Saúde: `/health/live`, `/health/ready`.

3. Frontend: ver [README do webapp](gestaocolaboradores-webapp/README.md).

## Verificação

```bash
dotnet build GestaoColaboradores.slnx -c Release
dotnet test GestaoColaboradores.slnx
```

Os testes de integração exigem Docker em execução.

## Migrations

```bash
dotnet ef migrations add <NomeMigration> --project GestaoColaboradores.Api --context AppDbContext --output-dir Infrastructure/Migrations
```
