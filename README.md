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

## Autenticação

ASP.NET Core Identity com bearer token nativo, sem papéis (todo usuário ativo tem acesso total). Detalhes em [`.codex/arquitetura-backend.md` §20](.codex/arquitetura-backend.md).

- **Access token** (15 min) no corpo do login e em `Authorization: Bearer`; o frontend o guarda só em memória.
- **Refresh token** (7 dias) apenas no cookie `__Secure-gc.refresh` (`HttpOnly`, `Secure`, `SameSite=Strict`, caminho `/api/v1/auth`), renovado a cada uso. Logout, troca de senha e desativação revogam todas as sessões do usuário.
- Proteções: bloqueio após 5 senhas erradas (15 min), resposta única para qualquer falha de login, rate limiting por IP, senha mínima de 12 caracteres sem senhas comuns, troca obrigatória da senha inicial, cabeçalhos de segurança e CSP no build do frontend.
- Sem cadastro público nem recuperação de senha.

### Criar usuário (somente o desenvolvedor)

1. Defina `Provisioning:Key` com um segredo de 32+ caracteres: `appsettings.Development.json` local ou variável `Provisioning__Key` em produção. Sem chave, o endpoint responde 404.
2. No Swagger, **Authorize → ProvisioningKey** com a chave e chame `POST /api/v1/users` com `email`, `displayName` e `initialPassword`.
3. Entregue a senha inicial à pessoa; no primeiro acesso ela é obrigada a trocá-la.

Desativar um usuário (encerra as sessões; o access token já emitido expira em até 15 min):

```sql
UPDATE users SET "IsActive" = 0, "SecurityStamp" = lower(hex(randomblob(16))) WHERE "NormalizedEmail" = upper('pessoa@exemplo.com');
```

Desbloquear antes dos 15 min: `UPDATE users SET "LockoutEnd" = NULL, "AccessFailedCount" = 0 WHERE ...`.

### Produção

- `Provisioning__Key`: só quando for criar usuários; deixe vazia no restante do tempo.
- `ApiDocumentation__Enabled`: Swagger fica desligado fora de Development; ligue temporariamente para provisionar.
- `Authentication__KeysPath`: diretório persistente (volume) para as chaves que assinam os tokens; perder o diretório encerra todas as sessões.
- `Security__KnownProxies__0` / `Security__KnownNetworks__0`: IP/rede do proxy ou túnel, para o rate limiting enxergar o IP real.
- `AllowedHosts`: restrinja ao domínio publicado.

## Executar localmente

1. API (cria `GestaoColaboradores.Api/App_Data/gestao-colaboradores.db` e aplica as migrations na inicialização):

   ```bash
   dotnet run --project GestaoColaboradores.Api --launch-profile http
   ```

   Swagger UI: http://localhost:5080/swagger · Saúde: `/health/live`, `/health/ready`.
   Copie `appsettings.Development.example.json` para `appsettings.Development.json` (ignorado pelo Git), troque `Provisioning:Key` por um segredo próprio e crie seu usuário (ver Autenticação).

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
