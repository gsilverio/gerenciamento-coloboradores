# Gestão de Colaboradores

Gestão de colaboradores alocados em eventos (ex.: aplicação do ENEM): catálogo de funções, cadastro do evento e colaboradores por função e sala, com presença e observações.

| Parte | Pasta | Stack |
|---|---|---|
| Backend | [`GestaoColaboradores.Api/`](GestaoColaboradores.Api/) | .NET 10, Minimal APIs, EF Core, PostgreSQL 17, Serilog, OpenAPI/Swagger UI |
| Testes | [`tests/GestaoColaboradores.Api.IntegrationTests/`](tests/GestaoColaboradores.Api.IntegrationTests/) | xUnit, WebApplicationFactory, PostgreSQL via Testcontainers (exige Docker) |
| Frontend | [`gestaocolaboradores-webapp/`](gestaocolaboradores-webapp/) | React 19, TypeScript, Vite, Tailwind 4, DataGrid Metronic |

Regras de arquitetura: [backend](.codex/arquitetura-backend.md) e [frontend](.codex/arquitetura-frontend.mdc).

## Fluxo atual

1. **Funções** — catálogo da empresa (nome único + descrição), reutilizado em todos os eventos dela; função em uso não é excluída. Toda empresa nasce com o catálogo da planilha de organização do ENEM.
2. **Eventos** — lista e cadastro (nome, data, local e, opcionalmente, as salas).
3. **Evento › Colaboradores** — nome, CPF (único no evento), função (opcional), sala (texto livre, conferido com as salas cadastradas), presença, alocação e observação.
   - **Lista**: edição direta na grade (duplo clique/Enter em nome, CPF, sala e observação; selects de função e presença; botão de alocação), linhas em vermelho para faltas e em amarelo para observações.
   - **Por função**: lista agrupada só com as funções que têm colaboradores no evento ("Sem função" primeiro), com totais por grupo; só consulta, com os grupos fechados ao abrir (as alterações são feitas na Lista).
   - **Salas**: número real, participantes, bloco, andar, tipo de atendimento, observação e vagas por função (nasce com 1 Chefe de sala e 1 Fiscal de sala; aceita outras). Preencher uma vaga escolhe alguém do evento sem sala. A sala da pessoa é texto livre com sugestões; número não cadastrado é sinalizado na linha, pode ser filtrado e cadastrado de uma vez pela aba Salas.
   - **Histórico da sala**: criação e tudo o que muda depois (dados e vagas da sala, entrada e saída de pessoas, presença, alocação, função e observação de quem está nela), com data, hora e autor.
   - **Vagas sem sala**: quantidade por função que não pertence a uma sala (ex.: Volante), definida na aba Salas.
   - **Favoritos**: pessoas marcadas com estrela na base são alocadas automaticamente ao se inscrever pelo link, na primeira vaga aberta entre as três funções que escolheram (sala e função, ou vaga sem sala). Os demais entram sem função, com as funções de interesse à vista para a coordenação aplicar.
   - **Exportar `.xlsx`** com todos os dados e o resumo.
   - **Adicionar colaborador** pelo CPF: quem está na base da empresa é só alocado (nome e referência do cadastro); quem não está tem o nome informado na hora e entra na base como cadastro pendente. O CPF é procurado em todo o sistema: quem tem cadastro só em outra empresa é reutilizado (só o nome aparece) e entra na base com o contato oculto até aceitar pelo link.
   - **Link de inscrição** (`/i/{código}`, sem login): a coordenação gera sob demanda, copia ou envia pelo WhatsApp. Quem já tem cadastro no sistema, em qualquer empresa, informa só o CPF e autoriza (entra na base da empresa do evento, se ainda não estiver); quem não tem preenche o cadastro e entra na base e na lista do evento juntos. A alocação continua a confirmar; o link vale 7 dias, sem passar do dia do evento, e pode ser renovado, trocado por outro (o anterior para de funcionar) ou encerrado.
4. **Trabalhe Conosco** (`/c/{código}`, link da empresa gerado em "Link do cadastro" na base de colaboradores, válido por 7 dias e renovável; sem login) — autocadastro na **base de colaboradores** da empresa do link, sem vínculo com evento: nome, CPF (repetido na mesma empresa é recusado sem sobrescrever; CPF já cadastrado por outra empresa só ganha o vínculo), telefone/WhatsApp, endereço completo, até três funções de interesse em ordem e observação, com aceite obrigatório do uso dos dados. Protegido por limite de requisições por IP e campo-armadilha anti-robô; não cria acesso ao sistema.
5. **Base** — **importar planilha** `.xlsx`/`.csv` (coluna A = nome, B = CPF), que cria cadastros pendentes, sinalizados até a própria pessoa concluir os dados pelo link; consulta com busca por nome/CPF e filtros por função de interesse, cidade, UF e favoritos; estrela para marcar favoritos; ficha com endereço e link de WhatsApp; botão para copiar o link do cadastro.
6. **Usuários da empresa** (`/users`, Responsável e Administrador) — incluir usuário, alterar papel e acesso, senha provisória.
7. **Plataforma** (`/platform`, administrador da plataforma) — empresas (criar com o primeiro responsável, renomear, ativar/desativar) e usuários de todas as empresas (desativação global, vínculos, senha provisória, administração da plataforma).

Banco PostgreSQL (desde 16/11/2026; os dados do SQLite antigo são copiados uma vez pelo comando `import-sqlite`, ver [docs/migracao-postgresql.md](docs/migracao-postgresql.md)). Mudanças de esquema chegam por migrations novas aplicadas na inicialização.

## Multi-tenant

Várias empresas no mesmo deploy e no mesmo banco, isoladas por `TenantId` e filtro global do EF; usuários globais com vínculo e papel por empresa; pessoa da base de colaboradores compartilhada entre empresas (cada uma com o próprio vínculo e aceite). Regras em [`.codex/arquitetura-backend.md` §21](.codex/arquitetura-backend.md) e histórico das decisões em [docs/planejamento-multi-tenant.md](docs/planejamento-multi-tenant.md). Os dados anteriores ao multi-tenant estão na empresa **Coordenação Yuri** (`coordenacao-yuri`).

- **Papéis por empresa:** Responsável (`Owner`), Administrador (`Admin`, gerencia só Membros) e Membro (`Member`, opera eventos, base e funções). Toda empresa mantém pelo menos um responsável ativo.
- **Administrador da plataforma** (`IsPlatformAdmin`): cria empresas e dá suporte a usuários de qualquer empresa, sem ver os dados de negócio de empresa em que não tem vínculo.
- **Empresa ativa por aba:** vai no token e é conferida no banco a cada requisição (vínculo removido perde acesso na requisição seguinte). Quem acessa várias empresas escolhe em `/select-tenant` ou no seletor do cabeçalho; cada aba pode usar uma empresa diferente.
- **Trabalhe Conosco por empresa:** `/c/{código}`, gerado na base de colaboradores (o endereço antigo pelo slug, `/t/{slug}/trabalhe-conosco`, só mostra link inválido).

## Autenticação

ASP.NET Core Identity com bearer token nativo; o papel vem do vínculo com a empresa ativa. Detalhes em [`.codex/arquitetura-backend.md` §20](.codex/arquitetura-backend.md).

- **Access token** (15 min) no corpo do login e em `Authorization: Bearer`; o frontend o guarda só em memória (o id da empresa ativa fica no `sessionStorage` da aba).
- **Refresh token** (7 dias) apenas no cookie `__Secure-gc.refresh` (`HttpOnly`, `Secure`, `SameSite=Strict`, caminho `/api/v1/auth`), renovado a cada uso. Logout, troca ou redefinição de senha e desativação revogam todas as sessões do usuário.
- Proteções: bloqueio após 5 senhas erradas (15 min), resposta única para qualquer falha de login, rate limiting por IP, senha mínima de 12 caracteres sem senhas comuns, troca obrigatória da senha inicial ou provisória, `Cache-Control: no-store` em toda a API, cabeçalhos de segurança e CSP no build do frontend.
- Sem cadastro público de usuários nem recuperação de senha por e-mail: a senha provisória é definida pela gestão da empresa (usuário só daquela empresa) ou pela plataforma (qualquer usuário) e entregue por fora.

### Usuários

1. **Primeiro administrador da plataforma:** defina `Provisioning:Key` (32+ caracteres; `appsettings.Development.json` local ou `Provisioning__Key` em produção — sem chave o endpoint responde 404), chame `POST /api/v1/users` no Swagger (**Authorize → ProvisioningKey**) com `email`, `displayName` e `initialPassword`, ou rode `scripts/provision-users.ps1`. Depois esvazie a chave.
2. **Empresas e usuários:** o administrador da plataforma cria cada empresa com o primeiro responsável em **Plataforma → Empresas**; responsáveis e administradores incluem os demais em **Usuários da empresa**.
3. Para tornar administrador da plataforma um usuário que já existe (ex.: os responsáveis migrados da Coordenação Yuri), no PostgreSQL:

   ```sql
   UPDATE "users" SET "IsPlatformAdmin" = TRUE WHERE "NormalizedEmail" = UPPER('pessoa@exemplo.com');
   ```

   Depois disso, outros administradores podem ser concedidos ou retirados pela tela **Plataforma → Usuários**.

### Produção

- `Provisioning__Key`: só quando for criar o primeiro administrador da plataforma; deixe vazia no restante do tempo.
- Swagger (`/swagger`) é público em todos os ambientes, mas as rotas exigem **Authorize → Bearer** (token do login) e o provisionamento, **Authorize → ProvisioningKey**. `ApiDocumentation__Enabled=false` desliga a documentação.
- `Authentication__KeysPath`: diretório persistente (volume) para as chaves que assinam os tokens; perder o diretório encerra todas as sessões.
- `Security__KnownProxies__0` / `Security__KnownNetworks__0`: IP/rede do proxy ou túnel, para o rate limiting enxergar o IP real.
- `Security__RateLimiting__PublicRegistrationPermitLimit`: inscrições em evento por minuto e por IP (padrão 30); aumente se um grupo grande for se inscrever na mesma rede.
- `AllowedHosts`: restrinja ao domínio publicado.

## Executar localmente

1. API (aplica as migrations no PostgreSQL configurado em `Persistence:ConnectionString` na inicialização):

   ```bash
   dotnet run --project GestaoColaboradores.Api --launch-profile http
   ```

   Swagger UI: http://localhost:5080/swagger · Saúde: `/health/live`, `/health/ready`.
   Copie `appsettings.Development.example.json` para `appsettings.Development.json` (ignorado pelo Git), informe a connection string do seu PostgreSQL (crie o banco `gestao_colaboradores` antes), troque `Provisioning:Key` por um segredo próprio e crie seu usuário (ver Autenticação › Usuários).

2. Frontend: ver [README do webapp](gestaocolaboradores-webapp/README.md) (`npm ci` e `npm run dev`, proxy para a API).

## Docker (deploy)

Uma única imagem com a API e o frontend: o build do Vite vai para `wwwroot/` e é servido pela própria API na mesma origem (rotas do SPA caem no `index.html`; caminhos `/api`, `/swagger`, `/openapi` e `/health` nunca). O PostgreSQL roda no serviço `db` (volume `db-data`, sem porta publicada; senha `POSTGRES_PASSWORD` no `.env`); as chaves dos tokens ficam no volume `app-data` (`/app/App_Data`).

```bash
cp .env.example .env      # ajuste POSTGRES_PASSWORD, PROVISIONING_KEY, ALLOWED_HOSTS etc.
docker compose up -d --build
```

A aplicação fica em http://localhost:8080, presa ao `127.0.0.1`: a publicação na internet é feita pelo túnel da Cloudflare (serviço `tunnel` do compose), sem abrir porta no roteador — passo a passo em [docs/deploy-cloudflared.md](docs/deploy-cloudflared.md). Na primeira subida, as migrations criam o banco já com o catálogo de funções da planilha. Para criar administradores da plataforma (lista em `scripts/provision-users.ps1`; senha lida de `.env.local` ou `-Password`, nunca do repositório), suba com `PROVISIONING_KEY` preenchida e rode:

```powershell
powershell -File scripts/provision-users.ps1 -BaseUrl http://localhost:8080 -ProvisioningKey <chave do .env>
```

O administrador da plataforma cria empresas e o primeiro Owner de cada uma (`POST /api/v1/platform/tenants`); Owner e Admin incluem os demais usuários da própria empresa (`POST /api/v1/tenant/members`). Depois esvazie `PROVISIONING_KEY` no `.env` e rode `docker compose up -d` (o provisionamento volta a responder 404; os dados ficam no volume). Backup: `pg_dump` do banco e cópia do volume `app-data` (chaves dos tokens), ver [docs/deploy-cloudflared.md](docs/deploy-cloudflared.md#7-operação).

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
