# Gestão de Colaboradores

Gestão de colaboradores alocados em eventos (ex.: aplicação do ENEM): catálogo de funções, cadastro do evento e colaboradores por função e sala, com presença e observações.

| Parte | Pasta | Stack |
|---|---|---|
| Backend | [`GestaoColaboradores.Api/`](GestaoColaboradores.Api/) | .NET 10, Minimal APIs, EF Core, SQLite (PostgreSQL quando escalar), Serilog, OpenAPI/Swagger UI |
| Testes | [`tests/GestaoColaboradores.Api.IntegrationTests/`](tests/GestaoColaboradores.Api.IntegrationTests/) | xUnit, WebApplicationFactory, SQLite temporário |
| Frontend | [`gestaocolaboradores-webapp/`](gestaocolaboradores-webapp/) | React 19, TypeScript, Vite, Tailwind 4, DataGrid Metronic |

Regras de arquitetura: [backend](.codex/arquitetura-backend.md) e [frontend](.codex/arquitetura-frontend.mdc).

## Fluxo atual

1. **Funções** — catálogo global (nome único + descrição), reutilizado em todos os eventos; função em uso não é excluída. A primeira migration de dados carrega as funções da planilha de organização do ENEM (sem duplicar nomes existentes).
2. **Eventos** — lista e cadastro (nome, data, local).
3. **Evento › Colaboradores** — nome, CPF (único no evento), função (opcional), sala (texto livre), presença, alocação e observação.
   - **Lista**: edição direta na grade (duplo clique/Enter em nome, CPF, sala e observação; selects de função e presença; botão de alocação), linhas em vermelho para faltas e em amarelo para observações.
   - **Por função**: lista agrupada só com as funções que têm colaboradores no evento ("Sem função" primeiro), com totais por grupo e troca de função pelo select da linha.
   - **Importar planilha** `.xlsx`/`.csv` (coluna A = nome, B = CPF) para pré-cadastro sem função; **Exportar `.xlsx`** com todos os dados e o resumo.

O banco SQLite local (`App_Data/`) é preservado entre execuções; mudanças de esquema chegam por migrations novas aplicadas na inicialização.

Sem autenticação nesta etapa.

## Executar localmente

1. API (cria `GestaoColaboradores.Api/App_Data/gestao-colaboradores.db` e aplica as migrations na inicialização):

   ```bash
   dotnet run --project GestaoColaboradores.Api --launch-profile http
   ```

   Swagger UI: http://localhost:5080/swagger · Saúde: `/health/live`, `/health/ready`.
   Opcional: copie `appsettings.Development.example.json` para `appsettings.Development.json` (ignorado pelo Git) para configurar CORS de acesso direto.

2. Frontend: ver [README do webapp](gestaocolaboradores-webapp/README.md) (`npm ci` e `npm run dev`, proxy para a API).

## Verificação

```bash
dotnet build GestaoColaboradores.slnx -c Release
dotnet test GestaoColaboradores.slnx
```

## Migrations

```bash
dotnet tool restore
dotnet ef migrations add <NomeMigration> --project GestaoColaboradores.Api --context AppDbContext --output-dir Infrastructure/Migrations
```
