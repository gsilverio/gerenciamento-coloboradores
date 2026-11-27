---
paths:
  - "GestaoColaboradores.Api/**/*"
  - "tests/GestaoColaboradores.Api.IntegrationTests/**/*"
  - ".codex/arquitetura-backend.md"
---

<!-- Gerado de .codex/arquitetura-backend.md. Nao editar este espelho; executar .claude/scripts/sync-architecture.ps1. -->

# Regras de arquitetura do backend — Gestão de Colaboradores

Vertical Slices + DDD para .NET 10 com Minimal APIs, ProblemDetails, Serilog, documentação pt-BR, OpenAPI/Swagger, sem MediatR, `Result<T>` em `Common`, construtores primários, migrations via EF CLI e build Release sem warnings.

Base: `EasyDFe/.cursor/rules/dotnet-vsa-ddd.mdc` (também usada no SmartContracts). Foram removidas as estruturas específicas do EasyDFe que não se aplicam aqui: pacotes NuGet internos (`EasyDFe.Shared`, `EasyDFe.Sefaz`) e seus scripts de versão, worker `Integrador`, Hangfire, Elasticsearch, pipelines de grande volume, cabeçalhos de tenant/CNPJ, exceções fiscais (CFOP, detalhe NFe) e stack Grafana/OTLP obrigatória. Caminhos e regras de negócio do EasyDFe não são dependências deste projeto.

## 1. Escopo e baseline

- Aplicar estas regras ao planejar, implementar e revisar o backend. A organização do frontend está em `arquitetura-frontend.mdc`.
- Baseline técnico: .NET 10, C#, ASP.NET Core Minimal APIs, EF Core, OpenAPI/Swagger UI, Serilog e FluentValidation (opcional).
- **Banco: PostgreSQL 17** (`Npgsql.EntityFrameworkCore.PostgreSQL`), adotado em 16/11/2026 antes do multi-tenant (o SQLite, usado desde 09/11/2026, serializava escritas no banco inteiro). Os dados do SQLite são copiados uma única vez pelo comando `import-sqlite` (`Infrastructure/Persistence/SqliteImport/`, ver `docs/migracao-postgresql.md`); `Microsoft.Data.Sqlite` existe só para esse comando. Código fora de `Infrastructure/Persistence/` não depende do provedor.
- Fixar versões do SDK (`global.json`), pacotes e ferramenta `dotnet-ef` (`dotnet-tools.json`). Não usar versões flutuantes nem atualizar major automaticamente.
- **Autenticação: ASP.NET Core Identity com bearer token nativo** (decisão de 11/11/2026), detalhada na seção 20. Sem cadastro público de usuários nem recuperação de senha por e-mail. O "Trabalhe Conosco" (decisão de 16/11/2026) é cadastro público na **base de colaboradores**, não cria usuário nem dá acesso ao sistema (seção 20).
- **Multi-tenant** (decisão de 16/11/2026): banco compartilhado com `TenantId` e filtro global do EF; usuários globais com vínculo e papel por tenant; pessoa da base de colaboradores global e compartilhada por vínculo. Regras na seção 21 e plano em `docs/planejamento-multi-tenant.md`. Implementado em 16–17/11/2026; o único item da seção 21 ainda sem código é a edição dos dados da pessoa pelo tenant dono (`OwnerTenantId`), que vale como alvo quando essa edição for criada.
- Uma regra arquitetural define **como** implementar; não aprova campos obrigatórios, regras trabalhistas ou funcionalidades. Confirmar decisões funcionais com o responsável.
- Não gerar projetos, migrations ou infraestrutura apenas para preencher a árvore abaixo.

## 2. Estrutura do projeto

- **Um único projeto** executável: `GestaoColaboradores.Api/`, com `Common/`, `Domain/`, `Features/`, `Infrastructure/` e `Program.cs` na raiz.
- Projeto de testes em `tests/GestaoColaboradores.Api.IntegrationTests/`.
- **Proibido** criar class libraries (`Domain`, `Application`, `Infrastructure`, `Shared`, `Contracts`) a não ser que seja explicitamente solicitado.

```text
GestaoColaboradores.Api/
  Common/
    Results/          # Result<T>, Unit
    Pagination/       # Page<T>, PaginationRequest
  Domain/             # entidades, value objects, enums — sem EF, HTTP ou DI
    Employees/
    Departments/
    Positions/
  Features/
    Employees/
      CreateEmployee/
        CreateEmployeeCommandHandler.cs
        CreateEmployeeEndpoints.cs
      ListEmployees/
        ListEmployeesQueryHandler.cs
        ListEmployeesEndpoints.cs
      EmployeesEndpointRegistration.cs
  Infrastructure/
    DependencyInjection/
    Endpoints/EndpointRouteBuilderExtensions.cs
    Http/              # tradução Result -> IResult, ProblemDetails
    OpenApi/           # filtros/transformers (enums como dropdown)
    Persistence/
      AppDbContext.cs
      Configurations/
      EnumColumnExtensions.cs
    Migrations/
    Observability/
    Identity/          # AppUser, tokens, provisionamento, política de senha
    Security/          # rate limiting, cabeçalhos, proxies confiáveis
  Program.cs
tests/GestaoColaboradores.Api.IntegrationTests/
```

A árvore é ilustrativa; os domínios reais acompanham os casos de uso aprovados.

- Dependências permitidas: `Features -> Domain, Common, Infrastructure`; `Infrastructure -> Domain, Common`; `Domain -> Common`; `Common` não depende das outras pastas.
- Namespaces coincidem com as pastas (`Features.Employees.CreateEmployee`). Tipos e membros C# em inglês; documentação, mensagens e textos para pessoas em pt-BR.
- Reutilização concreta dentro de um domínio pode ficar em `Features/{Domain}/Shared/`. Não chamar o handler HTTP de outro slice para compartilhar regra.

## 3. Proibição de abstrações desnecessárias

- **MediatR e similares são proibidos** — handlers são serviços simples injetados diretamente nos endpoints.
- **Repositórios proibidos** — usar `AppDbContext` diretamente nos handlers (`dbContext.Set<T>()`, `SaveChangesAsync()`). Sem repository genérico, `IAppDbContext` ou Unit of Work.
- **Sem `ApiController`** — apenas Minimal APIs (`MapGet`, `MapPost`, …); sem `AddControllers`/`MapControllers`.
- Interfaces só para fronteiras reais (armazenamento de arquivos, usuário atual, relógio). Não criar uma interface por classe.
- Sem workers, Hangfire, RabbitMQ, Redis, Elasticsearch, outbox ou cache distribuído como baseline. Necessidade concreta exige decisão documentada.

## 4. Organização de Features (Vertical Slices)

- Cada caso de uso fica em `Features/{Domain}/{UseCase}/`.
- Handler: `{UseCase}CommandHandler.cs` ou `{UseCase}QueryHandler.cs`.
- DTOs de request/response como **records inline** no arquivo do handler (se crescerem muito, em arquivo do próprio slice).
- Endpoint em `{UseCase}Endpoints.cs`, na mesma pasta do handler.

## 5. Registro de endpoints

- **Obrigatório:** todo slice HTTP expõe `Map{UseCase}Endpoints(this RouteGroupBuilder v1)` em `{UseCase}Endpoints.cs`, na mesma pasta do handler.
- **Proibido:** definir rotas de um slice em pasta irmã, pasta pai ou agregador com corpo de rotas.
- **Permitido:** `{Domain}EndpointRegistration.cs` em `Features/{Domain}/` **apenas com delegação** (`v1.MapCreateEmployeeEndpoints(); …`) — sem `MapGet`/`MapPost` no arquivo.
- **Permitido:** `Infrastructure/Endpoints/EndpointRouteBuilderExtensions.cs` como índice único (`MapAllEndpoints`) chamando os registros de domínio. `Program.cs` chama esse índice.
- Convenção de nome: sempre `*Endpoints.cs` (plural); método `Map{UseCase}Endpoints`.
- Ordem de registro: rotas literais antes de rotas com parâmetros (`/employees/export` antes de `/employees/{id:guid}`).
- Base das rotas: `/api/v1`. Constraints nos parâmetros (`{id:guid}`), nomes de rota únicos e tags por domínio.
- O endpoint faz binding, chama o handler e traduz o resultado. Não consulta o banco nem aplica regra de negócio.
- Exceções fora do padrão slice (em `Infrastructure/` ou `Program.cs`): health checks, Swagger/OpenAPI e a publicação do frontend (`Infrastructure/Endpoints/SpaHostingExtensions.cs`: `wwwroot/` estático e fallback para `index.html`, ativos só quando o build existe; caminhos `/api`, `/openapi`, `/swagger` e `/health` nunca recebem o `index.html`).

## 6. Estilo C#

- Nullable habilitado, implicit usings, namespaces file-scoped, records para contratos, tipos `sealed` quando não houver extensão prevista.
- Preferir **construtor primário** em handlers, serviços, middlewares e filtros cuja inicialização só captura dependências. Usar construtor clássico quando houver validação/transformação dos parâmetros ou múltiplos construtores.
- **Domínio** segue a seção 8 (construtor privado/protegido + factory); construtor primário em geral não se aplica.
- Registrar handlers, validadores, `AppDbContext` e serviços que o usam como **scoped**. Singleton só para serviços thread-safe sem dependências scoped.
- Options tipadas com `AddOptions<T>().Bind().Validate().ValidateOnStart()`; `TimeProvider` injetado para relógio substituível.
- Propagar `CancellationToken`. Proibido `.Result`, `.Wait()`, `async void`, `Task.Run` para simular I/O e operações paralelas no mesmo `DbContext`.
- Proibido service locator e `BuildServiceProvider` durante o registro.

## 7. Handlers

- Parâmetros do construtor: `AppDbContext`, `ILogger<T>`, validadores FluentValidation (opcionais) e serviços realmente usados.
- Método `HandleAsync(request, CancellationToken)` retorna `Task<Result<TResponse>>`; sem payload, `Result<Unit>`.
- Validação explícita no início do handler (`await validator.ValidateAsync(command, ct)`). Se falhar, retorna `Result<T>.Failure` — sem exceção.
- Logs estruturados com templates: `logger.LogInformation("Colaborador {EmployeeId} criado", id)` — nunca interpolação.

## 8. Domain Classes (entidades e value objects)

- Construtores **privados ou protected**.
- Instâncias criadas por **factories estáticas** (`Create`) que retornam `Result<T>`.
- Alterações por métodos com intenção (`Transfer`, `Terminate`, `UpdateContact`); sem setters públicos que contornem invariantes.
- **Não lançar exceções** para falhas de validação de negócio — usar `Result<T>.Failure`. Exceções apenas para casos verdadeiramente excepcionais (ex.: `ArgumentNullException` indicando bug).
- Agregados referenciam outros agregados por identidade. Coordenação entre agregados fica no handler.

## 9. Result<T>

- Tipo único em `Common/Results/`. **Proibido** duplicar por domínio ou slice.
- `Result<T>` possui `bool IsSuccess`, `T Value` (acesso apenas em sucesso), `string ErrorMessage` e `int ErrorStatusCode` (em falha) e `Match`. Sucesso e erro simultâneos são impossíveis.
- Endpoints convertem `Result` em `IResult` por extensão central (`ToHttpResult()` em `Infrastructure/Http/`):
  - Sucesso → `Results.Ok(valor)` (ou `Created` com `Location` em criação, `NoContent` quando aplicável).
  - Falha → `Results.Problem(detail: result.ErrorMessage, statusCode: result.ErrorStatusCode)`.
- ProblemDetails inclui `traceId`. Nunca retornar stack trace, SQL ou mensagem interna do provedor.

## 10. Contratos HTTP, enums e paginação

- Não retornar entidades EF, navegações ou `IQueryable`. Projetar para DTOs com mapeamento explícito, sem biblioteca de mapeamento.
- JSON em camelCase. Datas de calendário `YYYY-MM-DD` (`DateOnly`); instantes com offset na entrada e persistidos em UTC.
- DTOs de **resposta** não expõem `enum` CLR: usar `string` com o nome do membro C# (`enum.ToString()`, PascalCase: `Active`, `OnLeave`).
- **Entrada (query, path, header):** parâmetros que representam enums de domínio usam o tipo **`enum` CLR** para binding pelo nome do membro. **Proibido** `string` + `Enum.TryParse` em parâmetros de endpoint.
- **Corpo JSON (request):** propriedades enum com `[property: JsonConverter(typeof(JsonStringEnumConverter))]`. **Proibido** `JsonStringEnumConverter` global em `ConfigureHttpJsonOptions`.
- **OpenAPI/Swagger:** todo enum de entrada aparece como `type: string` + `enum: ["MemberName", …]` (dropdown na UI), via filtro/transformer em `Infrastructure/OpenApi/` aplicado só a tipos `enum` CLR. Proibido documentar enum como `string` livre.
- Testes de integração que deserializam DTOs assertam `string`, não enum CLR.
- **Paginação:** toda listagem retorna `Page<T>` de `Common/Pagination/` — **proibido** declarar records de listagem por slice com `Items`/`Page`/`TotalCount` repetidos (divergência observada no EasyDFe: `Total` vs `TotalCount`, `int` vs `long`). Só o envelope é compartilhado; DTO do item, filtros e ordenação ficam no slice.
  - `Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount)` (`PageNumber` serializado como `page`, pois C# não permite membro com o nome do tipo) com `TotalPages`, `HasPreviousPage` e `HasNextPage` **calculados**. JSON: `items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasPreviousPage`, `hasNextPage`.
  - `PaginationRequest(Page = 1, PageSize = 20)` concentra default, máximo (`MaxPageSize = 100`) e normalização; endpoints recebem com `[AsParameters]` e não repetem esses limites.
  - Paginação por offset (`Skip`/`Take`) via extensão `ToPageAsync(request, ct)` em `Infrastructure/Persistence/`. Ordenação explícita no slice, sempre com desempate por `Id` (UUID v7).
- Endpoints com `.WithSummary("...")` e `.WithDescription("...")` em pt-BR; Swagger com título e descrição em português.
- Autorização: verificada no servidor, resolvida na infraestrutura (fallback policy exige usuário autenticado; exceções com `AllowAnonymous` explícito); domínio não depende de `HttpContext` nem de claims. CORS com origens explícitas.

## 11. Enums persistidos

- **Proibido** persistir enum como inteiro (`HasConversion<int>()` ou coluna numérica): o valor gravado deve ser legível e estável.
- Todo enum persistido é tipo `ENUM` nativo do PostgreSQL, registrado em `Infrastructure/Persistence/PostgresEnums.cs` (`MapEnum<T>` em `UseNpgsql`), tipo e rótulos em **snake_case** (`attendance_status`, `present`). Novos valores exigem migration via EF CLI (`ALTER TYPE ... ADD VALUE`).
- **Proibido `enum.ToString()` dentro de consulta EF:** o PostgreSQL devolve o rótulo (`present`), não o nome do membro. Projetar o enum e converter no cliente (método estático na projeção final, como `EventStaffMemberResponse.AttendanceName`).
- A troca de provedor de 16/11/2026 recriou as migrations (`InitialCreate` para PostgreSQL); migrations do SQLite não são reaproveitadas.

## 12. EF Core e migrations

- `AppDbContext` em `Infrastructure/Persistence/`; mapeamentos em `IEntityTypeConfiguration<T>` em `Configurations/`, aplicados pelo assembly. Sem atributos de EF nas entidades do domínio.
- **Tabelas** em **snake_case** via `ToTable(...)` (`employees`, `employee_contracts`).
- **Colunas** em **PascalCase**, alinhadas às propriedades C# (`HasColumnName` só em exceção documentada). Não misturar snake_case nas colunas.
- SQL textual cita identificadores (`"DepartmentId"`) e é sempre parametrizado.
- `decimal` com precisão explícita para valores monetários (salário). Configurar nullability, tamanho de strings, FKs, índices únicos (ex.: CPF) e comportamento de exclusão explicitamente; sem cascade delete que apague histórico.
- `DateTimeOffset` vira `timestamp with time zone` e só aceita offset zero: gravar sempre instantes UTC (`TimeProvider.GetUtcNow()` ou `ToUniversalTime()` na fronteira). `DateOnly` vira `date`, `Guid` vira `uuid`. Busca textual sem acento/caixa usa coluna normalizada (`Normalized*`) mantida pelo domínio, não funções do provedor. Connection string (`Persistence:ConnectionString`) é segredo: `appsettings.Development.json` local ou variável de ambiente.
- Violações de unicidade concorrentes (checagem prévia no handler + índice único) são traduzidas para 409 por `DbUpdateException.IsUniqueConstraintViolation()` em `Infrastructure/Persistence/`.
- Leituras com `AsNoTracking`, projeção, filtros e paginação antes de materializar. Sem lazy loading e sem N+1.
- Edições concorrentes usam token de concorrência e versão esperada pelo cliente; `DbUpdateConcurrencyException` vira 409.
- Edições concorrentes usam coluna `Version` (`Guid`, UUID v7) como `IsConcurrencyToken()`, renovada pelo domínio a cada alteração.
- **Toda migration é criada via EF CLI:**

```bash
dotnet ef migrations add <NomeMigration> --project GestaoColaboradores.Api --context AppDbContext --output-dir Infrastructure/Migrations
```

- **Aplicação automática em runtime** — `ApplyMigrationsAsync()` em `Program.cs` executa `Database.MigrateAsync()` na subida da API; falha de migration impede a inicialização. Não usar `EnsureCreated`.
- Sem seed automático de dados de negócio; fixtures de teste só em bancos descartáveis. **Exceção autorizada em 09/11/2026:** catálogo inicial de funções extraído da planilha de organização, declarado em `Infrastructure/Persistence/Seeds/StaffRoleSeed.cs` (`HasData`, IDs fixos) e aplicado uma única vez pela migration `AddStaffAllocationAndSeedRoles`, que insere apenas nomes ainda inexistentes. Não estender a eventos ou colaboradores. Com multi-tenant, esse catálogo pertence ao tenant padrão e é **copiado por código** (IDs novos) para cada tenant criado pela plataforma (seção 21); o tenant padrão é o único dado de tenancy semeado por migration.
- **Bancos preservados:** o banco de desenvolvimento e o de produção guardam dados reais de uso. Depois que uma migration foi commitada, mudanças de esquema são sempre migrations novas e aditivas — proibido regerar migrations já commitadas, apagar o banco ou limpar registros que não foram criados pela própria verificação. Migrations com dados devem tolerar registros já existentes e ser validadas numa cópia do banco (ex.: `pg_dump`/`pg_restore` num banco temporário) antes de aplicar.

## 13. Identificadores (UUID v7)

- **Toda geração de `Guid` usa `Guid.CreateVersion7()`** — nunca `Guid.NewGuid()`. Inclusive em testes (ou `Guid.Empty` quando determinístico).
- IDs externos (ex.: `sub` do provedor de identidade) são persistidos como vieram.
- Coluna `uuid` no PostgreSQL.

## 14. Dados pessoais, histórico e auditoria

- O sistema trata dados pessoais (CPF, endereço, contato, salário). **Nunca** logar esses valores, documentos anexos, tokens ou connection strings; logar apenas IDs.
- Alterações relevantes de colaborador (admissão, mudança de cargo/salário/lotação, desligamento) preservam histórico (valor anterior, novo, instante, autor quando houver identidade) na **mesma transação** da alteração.
- Exclusão física de colaborador não é exposta por padrão; preferir desligamento/inativação.
- Arquivos (quando houver) ficam atrás de uma fronteira de armazenamento; o banco guarda metadados.
- Segredos fora do Git: `appsettings.Development.json` local/ignorado ou variáveis de ambiente.

## 15. Documentação e logging

- **Código:** membros públicos documentados com XML comments em **pt-BR**, explicando invariantes — sem comentários que repetem o nome.
- **README.md** mantido atualizado após mudanças estruturais, apenas com visão geral concisa. Documentação aprofundada nos comentários do código e em `docs/`.
- Serilog como provedor de `ILogger<T>`: console em Development (texto), JSON compacto fora dele. Templates estruturados sempre.
- Distinguir rejeição esperada (Warning) de falha técnica (Error, exceção registrada uma vez no handler global).
- Health checks `/health/live` e `/health/ready` (readiness verifica o banco).
- Stack externa de observabilidade (OTLP/Grafana) não é obrigatória para iniciar a API; incluir só com necessidade real.

## 16. Testes

- **Apenas testes de integração** — testes unitários são proibidos.
- xUnit + `WebApplicationFactory` contra o **mesmo provedor de produção**, com as migrations da aplicação; cada teste simula a chamada HTTP completa e asserta dados persistidos, não só o status. PostgreSQL via **Testcontainers** (`postgres:17-alpine`, um contêiner por execução e um banco por fixture, em `TestDatabase`); exige Docker. Nada de EF InMemory ou SQLite.
- Dados de teste fictícios: CPFs gerados com dígitos verificadores válidos pelo helper de teste; nunca copiar dados reais de planilhas.
- **xUnit1030:** proibido `.ConfigureAwait(false)` em métodos `[Fact]`/`[Theory]`.
- Relógio controlado (`TimeProvider` fake) e dados isolados; sem sleeps arbitrários.

## 17. Qualidade de compilação (Release zero-warning)

- `dotnet build GestaoColaboradores.Api -c Release` deve terminar com **0 avisos CS**. Não introduzir `#pragma warning disable` salvo exceção documentada.
- **CS8602:** não encadear propriedades após um único `?.` quando intermediários também são anuláveis (`a?.B?.C`, não `a?.B.C`).
- **CS9113:** todo parâmetro do construtor primário deve ser usado ou removido — não injetar dependências "por precaução".
- **CS8604:** validar/coalescer coleções antes de passar a APIs não anuláveis.
- **CS8620:** alinhar nullability em expressões de propriedades complexas do EF (`OwnsOne`, `ComplexProperty`).
- **CS0618:** substituir APIs obsoletas na hora, sem acumular.

## 18. Encoding e arquivos de build

- Preservar UTF-8 em `.md`, `.mdc`, `.cs`, `.csproj`, `.props` e `.targets`.
- **Proibido** regravar `.csproj`/`.props`/`.targets` por parser XML do PowerShell (`[xml]` + `Save`, `Get-Content` sem `-Encoding UTF8`). Edições são localizadas; scripts usam `ReadAllText`/`WriteAllText` UTF-8 sem BOM e regex na primeira ocorrência.
- `Directory.Build.props`, se existir, contém apenas configurações comuns pequenas, sem comentários extensos ou caracteres não-ASCII.

## 19. Checklist de um slice

1. Pasta própria em `Features/{Domain}/{UseCase}/` com handler + `*Endpoints.cs` e registro delegado.
2. Regra de negócio no domínio (factory/método) com `Result<T>`; validação de entrada no handler.
3. `AppDbContext` direto, consulta com projeção/paginação, tabela snake_case, colunas PascalCase, enums como `ENUM` nativo.
4. Contrato com enums PascalCase, OpenAPI com dropdown, `WithSummary`/`WithDescription` pt-BR.
5. Histórico na mesma transação quando a alteração for relevante; nenhum dado pessoal em log.
6. Teste de integração contra o provedor real (PostgreSQL via Testcontainers) assertando dados.
7. Build Release sem warnings; README/documentação atualizados.

## 20. Autenticação e segurança (decisão de 11/11/2026)

- **ASP.NET Core Identity** (`AddIdentityCore` + `AddSignInManager`), sem `MapIdentityApi` (expõe registro público e recuperação por e-mail). `AppUser : IdentityUser<Guid>` fica em `Infrastructure/Identity/` por depender do Identity; IDs com `Guid.CreateVersion7()`. `AppDbContext` herda de `IdentityUserContext<AppUser, Guid>`; tabelas `users`, `user_claims`, `user_logins`, `user_tokens` (snake_case), colunas PascalCase. **Papéis não usam as tabelas de papéis do Identity**: o papel fica no vínculo do usuário com o tenant (seção 21) e o administrador da plataforma é `AppUser.IsPlatformAdmin`.
- A fallback policy exige usuário autenticado **com tenant ativo** em toda rota; só login, renovação, provisionamento, health checks, OpenAPI, a inscrição em evento e o "Trabalhe Conosco" (rotas públicas por código de link, a da lista de funções só com id e nome) usam `AllowAnonymous`. Rota nova nasce protegida e exigindo tenant; exceções sem tenant são marcadas explicitamente (seção 21).
- **Tokens** (bearer nativo, `IdentityConstants.BearerScheme`, protegidos pelo Data Protection):
  - access token curto (`Authentication:AccessTokenLifetime`, padrão 15 min), devolvido no corpo e enviado em `Authorization: Bearer`;
  - refresh token (`Authentication:RefreshTokenLifetime`, padrão 7 dias) **apenas** no cookie `__Secure-gc.refresh` (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/v1/auth`), nunca no corpo; renovado a cada uso;
  - revogação pelo **security stamp**: logout, troca de senha, redefinição de senha pela gestão da empresa e desativação (`IsActive = false`) invalidam todos os refresh tokens do usuário; o access token expira em até 15 min.
- Chaves do Data Protection persistidas em `App_Data/keys` (volume em contêiner); sem isso, todo reinício invalida as sessões.
- **Login:** `CheckPasswordSignInAsync` com lockout (5 falhas → 15 min); resposta única "E-mail ou senha inválidos." para usuário inexistente, inativo, bloqueado ou senha errada; usuário inexistente também passa por verificação de hash fictício para não revelar existência pelo tempo de resposta.
- **Senha:** mínimo de 12 caracteres sem exigência artificial de símbolos; validador recusa senhas comuns e senhas que contenham o e-mail. `MustChangePassword` bloqueia no servidor toda rota além de `me`, `change-password` e `logout`.
- **Provisionamento de usuários:** `POST /api/v1/users`, sem login, exige o header `X-Provisioning-Key` igual a `Provisioning:Key` (segredo fora do Git, comparação em tempo constante). Sem chave configurada o endpoint responde 404. Usuários nascem com `MustChangePassword = true`. Com multi-tenant cria apenas **administradores da plataforma** (`IsPlatformAdmin`, sem vínculo com empresa); usuários de empresa são incluídos pela gestão do tenant ou da plataforma (seção 21).
- **Cadastro público "Trabalhe Conosco"** (decisão de 16/11/2026): grava apenas na base de colaboradores (`collaborators`, sem vínculo com evento), com aceite obrigatório do uso dos dados (`ConsentAcceptedAt`). Não devolve dados; CPF já cadastrado responde 409 sem sobrescrever (atualização só pela coordenação). Anti-robô: política `auth` de rate limiting e campo-armadilha `website`, cujo preenchimento descarta o envio com a mesma resposta de sucesso. A listagem da base é protegida. O vínculo ao evento copia nome e CPF para a alocação e guarda `CollaboratorId`. Com multi-tenant, rota pelo código do link da empresa, base compartilhada e aceite por tenant conforme a seção 21, que prevalece sobre este item onde divergir.
- **Inscrição em evento por link** (decisão de 25/11/2026), em `Features/EventRegistration/`: o link é gerado sob demanda (`POST /events/{id}/registration/link`): `RegistrationCode` de 192 bits em base64url, único no sistema e sem relação com o id do evento, e `RegistrationExpiresAt` em 7 dias, sem passar do dia do evento (horário de Brasília). `keepCode` renova o prazo; sem ele, o código novo invalida o anterior na hora. A coordenação também pode encerrar (`PUT /events/{id}/registration`); ambos com `expectedVersion`. O endereço público (`/i/{code}`) e as rotas `/event-links/{code}` não trazem a empresa: `.UsePublicTenantByEventLink()` resolve o tenant ativo pelo código em `Infrastructure/Tenancy/` (404 se não existir). `GET /event-links/{code}` (só dados do evento e situação `Open`/`Expired`/`Closed`), `POST .../registrations` (CPF de quem já tem cadastro no sistema, com aceite obrigatório) e `POST .../sign-up` (cadastro completo e inscrição na mesma transação, com `CollaboratorEnrollment`, compartilhado com o "Trabalhe Conosco"). As respostas trazem apenas `Registered`, `AlreadyRegistered` ou `SignUpRequired`, nunca dados da pessoa; a busca por CPF é **global** (decisão de 25/11/2026, pedido do responsável): pessoa cadastrada só em outro tenant entra no evento e na base deste, sem novo cadastro, sem mudança de dados e com a mesma resposta de quem já era da base; `SignUpRequired` só para CPF sem cadastro no sistema. O aceite é exigido de todos, para a resposta não revelar em que base a pessoa está. CPF já no evento não é duplicado nem alterado, só passa a referenciar o cadastro da base. A inscrição não confirma alocação. Informar só o CPF foi pedido do responsável: quem tem o link consegue saber se um CPF tem cadastro no sistema e inscrever outra pessoa, e o tenant do evento passa a ver os dados dela; as contenções são o código não adivinhável, o limite por IP, o campo-armadilha e a confirmação pela coordenação.
- **Rate limiting** nativo por IP: política `auth` (login, renovação, provisionamento, cadastro público), política `public-registration` (inscrição em evento, 30/min, separada para um grupo na mesma rede não bloquear o login) e limite global. O IP vem de `ForwardedHeaders` apenas de proxies listados em `Security:KnownProxies`/`KnownNetworks`.
- **Cabeçalhos:** `X-Content-Type-Options`, `Referrer-Policy: no-referrer`, `X-Frame-Options: DENY`, CSP `default-src 'none'; frame-ancestors 'none'` nas respostas da API e `Cache-Control: no-store` em todas as respostas de `/api` (decisão de 17/11/2026: eventos também trazem CPF da equipe). Swagger UI e `/openapi/v1.json` são públicos (decisão de 11/11/2026; desligáveis com `ApiDocumentation:Enabled=false`), mas as rotas documentadas continuam protegidas: testá-las exige **Authorize → Bearer** com o token do login. Sem `EnablePersistAuthorization` (guardaria o token no `localStorage`).
- **Logs:** apenas `UserId`; nunca e-mail, senha, token ou chave de provisionamento.
- **Deploy:** imagem única (`Dockerfile` na raiz) com a API servindo o build do frontend na mesma origem; páginas do frontend recebem a CSP do build mais `frame-ancestors 'none'` por cabeçalho (manter `SecurityExtensions` e `vite.config.ts` alinhados). PostgreSQL no serviço `db` do compose (volume `db-data`, sem porta publicada, senha em `POSTGRES_PASSWORD`); chaves dos tokens no volume `/app/App_Data`; porta da aplicação publicada só em `127.0.0.1`, com exposição pela internet via túnel.
- **Testes:** `ApiFixture.CreateClient()` devolve cliente autenticado; testes de segurança usam host próprio quando precisam de limites diferentes.

## 21. Multi-tenant (decisão de 16/11/2026)

- **Modelo:** um deploy, um banco. Dados de negócio carregam `TenantId`; não criar banco, schema ou contêiner por tenant.
- **Tabelas:** `tenants` (`Name`, `Slug` único `^[a-z0-9-]{3,40}$`, `IsActive`) e `tenant_memberships` (`ITenantOwned`: `TenantId`, `UserId`, `Role`: `Owner`/`Admin`/`Member`, `IsActive`; único `(TenantId, UserId)`). Os vínculos de todas as empresas de um usuário só são lidos por `TenantAccess` (`Infrastructure/Tenancy/`) e pela plataforma. Tenant padrão dos dados anteriores: **Coordenação Yuri** / `coordenacao-yuri`, com Id fixo semeado pela migration de tenancy.
- **Entidades do tenant** implementam `Domain/Tenants/ITenantOwned` (`Guid TenantId`) e recebem o tenant na factory (`Create(tenantId, …)`); o domínio não lê `HttpContext`. Índices únicos e de busca dessas entidades começam por `TenantId`.
- **Isolamento na infraestrutura** (`Infrastructure/Tenancy/`):
  - `ITenantContext` scoped (`TenantId`, `Role`, `IsPlatformAdmin`; `RequireTenantId()` nos handlers que criam dados), definido uma única vez por requisição por `TenantContext.Set`;
  - `UseTenantResolution` (depois da autenticação, antes da autorização) lê a claim `gc:tenant_id` do token e **confere no banco** a cada requisição usuário ativo, vínculo ativo e tenant ativo (`TenantAccess`); papel e administrador da plataforma também vêm do banco, nunca do token. rotas públicas marcadas com `.UsePublicTenantBySignUpLink()` ou `.UsePublicTenantByEventLink()` (ainda com `AllowAnonymous` explícito) usam o tenant **ativo** dono do código `{code}` da rota, mesmo com token, e o `TenantRequiredFilter` responde 404 quando o código não existe ou o tenant está inativo. Não há mais rota pública no tenant padrão;
  - filtro global nomeado `AppDbContext.TenantFilter` (`"Tenant"`) em todo `ITenantOwned`, aplicado por convenção no `AppDbContext`; sem tenant resolvido o filtro compara com `Guid.Empty` e não devolve nada (falha fechada);
  - interceptor `TenantWriteGuard` lança exceção se uma entidade `ITenantOwned` for incluída, alterada ou excluída fora do tenant ativo (bug, não regra de negócio).
- **Migrations de tenancy:** colunas novas de tenant nascem com o tenant padrão como valor padrão (removido na mesma migration) e IDs gerados em SQL usam UUID v7 (expressão sobre `gen_random_uuid()`, como na `AddTenancy`).
- **Proibido** `IgnoreQueryFilters()` e SQL cru sobre tabelas de tenant fora de `Infrastructure/Tenancy/` e dos slices `Features/Platform/`. Handlers nunca filtram `TenantId` à mão nem recebem tenant de query, rota ou corpo (exceto troca de tenant e rotas de plataforma, que validam o vínculo).
- **Referências entre agregados** (`RoleId`, `EventId`, vínculos) são buscadas pela consulta filtrada; id de outro tenant resulta em 404, igual a inexistente.
- **Criação de empresas e usuários** (decisão de 16/11/2026): só o administrador da plataforma cria empresa (`POST /platform/tenants`), já com o catálogo inicial de funções copiado e o primeiro Owner, e inclui usuário com qualquer papel em qualquer empresa (`POST /platform/tenants/{id}/members`, suporte). Na empresa ativa (`/tenant/members`, política `TenantAdmin`), Owner inclui qualquer papel e Admin inclui apenas `Member`; ninguém inclui usuário em outra empresa. A inclusão usa `TenantMemberProvisioning` (`Infrastructure/Tenancy/`): e-mail novo cria o usuário com senha inicial e troca obrigatória; e-mail existente só ganha o vínculo, mantendo nome e senha. A plataforma grava dados de uma empresa sem vínculo nela apenas dentro de `TenantContext.AllowPlatformWrites(tenantId)`. Suporte da plataforma (decisão de 17/11/2026): `PUT /platform/tenants/{id}` (nome e situação; slug imutável; empresa inativa bloqueia acesso e cadastro público sem apagar dados), `GET /platform/users` (todos os usuários com vínculos de todas as empresas, sem N+1), `PUT /platform/users/{id}` (nome, situação global e administração da plataforma, versão = `ConcurrencyStamp`; desativar renova o security stamp e é recusado se deixar empresa ativa sem Owner; a plataforma mantém um administrador ativo, com trava dos administradores; ninguém desativa nem rebaixa a si mesmo), `POST /platform/users/{id}/password-reset` (qualquer usuário, inclusive de várias empresas; nunca a própria) e `PUT /platform/tenants/{tenantId}/members/{membershipId}` (papel e situação de vínculo em qualquer empresa, com a regra do último Owner). E-mail de login não é alterado. Senha provisória (empresa e plataforma) passa por `UserManager.ResetToTemporaryPasswordAsync` (`Infrastructure/Identity/`).
- **Usuários:** `AppUser` é global (e-mail, senha, nome e `IsActive` valem para todos os tenants). Admin de tenant só altera credenciais e dados de usuário que pertence **exclusivamente** ao seu tenant; demais casos só o próprio usuário ou o administrador da plataforma. Listagens de membros nunca revelam vínculos com outros tenants; incluir e-mail já existente responde igual a criar novo. O último `Owner` ativo (vínculo ativo de usuário ativo) não pode ser removido, rebaixado nem desativado: `TenantOwnerGuard` (`Infrastructure/Tenancy/`) conta os demais Owners, fora do filtro e restrito ao tenant informado (vale para a empresa ativa e para a plataforma), dentro da transação da alteração depois de travar a linha do tenant (`FOR UPDATE`), serializando alterações concorrentes de Owner. Na empresa ativa (`PUT /tenant/members/{membershipId}`, com `expectedVersion`), Owner altera papel e situação de qualquer vínculo e Admin só ativa ou desativa `Member`, sem mudar papel. Redefinição de senha (`POST /tenant/members/{membershipId}/password-reset`) define senha provisória com troca obrigatória, desbloqueia o login e renova o security stamp; só para usuário exclusivo do tenant que não é administrador da plataforma (`TenantAccess.IsExclusiveToTenantAsync`; senão 403), nunca a própria (troca de senha), e Admin só de `Member`.
- **Token** (estratégia "token + conferência no banco", decisão de 16/11/2026): claims `gc:tenant_id`, `gc:tenant_role` e `gc:platform_admin`, para o cliente ler sem chamar `me` (`AuthTokenResponse` traz `tenantId` e `tenantRole`). O servidor **não autoriza pelo token**: vínculo, papel e administrador da plataforma são conferidos no banco a cada requisição e o banco prevalece (rebaixar ou remover vale na requisição seguinte). Login entra direto quando há exatamente um tenant acessível; com vários (ou nenhum), a sessão fica sem tenant até `POST /auth/switch-tenant`. A renovação aceita `{ tenantId }` (o da aba) e reconfere o vínculo; sem acesso, a sessão volta sem tenant (nunca troca de empresa sozinha). Rotas que funcionam sem tenant (login, renovação, logout, `me`, troca de tenant, troca de senha, provisionamento, plataforma) são marcadas com `.AllowWithoutTenant()`; as demais recebem 403 "Selecione uma empresa para continuar." do `TenantRequiredFilter`.
- **Tutoriais vistos** (decisão de 25/11/2026): `user_tutorials` (chave `UserId` + `Tutorial`, enum `tutorial`) é global como o usuário, sem `TenantId`; gravada por `PUT /auth/me/tutorials/{tutorial}` (idempotente, `.AllowWithoutTenant()`, só do próprio usuário) e devolvida em `completedTutorials` do `me`. Tutorial de tela nova exige valor no enum e migration.
- **Políticas** (`TenancyPolicies`, avaliadas sobre o `ITenantContext`): vínculo ativo (qualquer papel) para rotas de negócio; `TenantAdmin` (Admin/Owner) para gestão de membros; `TenantOwner` para dados do tenant e Admins; `PlatformAdmin` para `/api/v1/platform/*`. O administrador da plataforma acessa **qualquer tenant ativo** como `Owner`, sem vínculo (decisão de 26/11/2026, pedido do responsável, para acompanhar e apoiar as coordenações nas mesmas telas): `TenantAccess` o lista em todos os tenants ativos e aceita a troca para qualquer um; tenant inativo continua fechado. O acesso não cria vínculo, então ele não aparece entre os usuários da empresa nem conta como Owner para a regra do último Owner.
- **Base de colaboradores compartilhada:**
  - `collaborators` é **global** (dados da pessoa, CPF único no sistema) com `OwnerTenantId`, o tenant que cadastrou primeiro; `tenant_collaborators` (`ITenantOwned`) guarda o vínculo, as funções de interesse do catálogo do tenant, a marca de favorito e o aceite LGPD dado àquele tenant;
  - consultas da base partem do vínculo; pessoa sem vínculo com o tenant ativo responde 404;
  - dados pessoais só são editados pelo tenant dono (`OwnerTenantId`), com histórico; os demais recebem 403 e editam apenas o próprio vínculo;
  - o "Trabalhe Conosco" é pelo **link da empresa** (decisão de 26/11/2026, substitui o slug, que deixou de servir de endereço público): `sign_up_links` (`ITenantOwned`, um por tenant) guarda `Code` de 192 bits em base64url, único no sistema e sem relação com o nome ou o id da empresa, e `ExpiresAt` em 7 dias. A coordenação (qualquer papel) consulta e gera em `GET/POST /collaborators/sign-up-link` (`keepCode` renova o prazo; sem ele, o código novo invalida o anterior na hora; `expectedVersion` nula enquanto não há link). Rotas públicas: `GET /api/v1/sign-up-links/{code}` (nome da empresa e situação `Open`/`Expired`), `GET .../roles` e `POST .../collaborators` (link expirado responde 409). As rotas `/public/{slug}...` foram removidas e o endereço antigo `/t/{slug}/trabalhe-conosco` só mostra link inválido. O link de inscrição em evento lista as funções em `GET /event-links/{code}/roles`. Regras do cadastro: CPF novo cria pessoa e vínculo; CPF existente sem vínculo cria só o vínculo, sem sobrescrever dados e com a **mesma resposta** de um cadastro novo; CPF já vinculado ao tenant responde 409. Tenant nenhum descobre a existência da pessoa em outro, exceto pela inscrição no link do evento (seção 20).
- **Salas do evento** (decisão de 25/11/2026), em `Features/EventRooms/`: `event_rooms` (número único no evento, participantes, bloco, andar, enum `room_service_type`, observação) e `event_room_positions` (vagas por função, parte da sala, mínimo de 2 no total). Sem vagas informadas, a sala nasce com 1 Chefe de sala e 1 Fiscal de sala, localizados pelo nome no catálogo do tenant; `POST /events` aceita `rooms` na mesma transação. **A pessoa pertence à sala pelo número digitado** (`EventStaffMember.NormalizedRoom` = `EventRoom.NormalizedNumber`), sem FK: o texto continua livre e `roomUnregistered` sinaliza número fora das cadastradas (só quando o evento tem salas cadastradas). Renumerar a sala atualiza as pessoas na mesma transação; excluir a sala não altera as pessoas; excluir evento vazio exclui as salas. `POST /events/{id}/rooms/from-staff` cadastra as salas já digitadas. Função com vaga em sala não é excluída.
- **Cadastro pendente** (decisão de 25/11/2026): a importação de planilha (nome e CPF) é da **base** (`POST /collaborators/import`, substitui a importação por evento) e grava `pending_collaborators` (`ITenantOwned`, CPF único no tenant), sem criar pessoa global, vínculo nem aceite. A listagem da base une concluídos e pendentes numa só ordem (`isPending`; contato e endereço nulos). Concluir o cadastro (`CollaboratorEnrollment`) remove o pendente e liga à pessoa as alocações do tenant com o mesmo CPF sem referência, sem mudar função, sala, presença nem alocação; nos eventos de hoje em diante (horário de Brasília) a alocação passa a usar o nome do cadastro, e os passados guardam o nome da época (decisão de 26/11/2026). O formulário público do pendente vem em branco: nada do pré-cadastro é pré-preenchido, a própria pessoa reescreve os dados. Pendente pode ser vinculado a evento, não pode ser favorito e é removível (`DELETE /collaborators/pending/{id}`); o nome importado nunca é exposto nas rotas públicas.
- **Inclusão no evento pelo CPF** (decisão de 25/11/2026): `POST /events/{id}/staff` usa o nome e a referência de quem está na base do tenant; CPF fora dela cria também o cadastro pendente, na mesma transação. A busca é **global** pelo CPF completo (decisão de 25/11/2026, pedido do responsável; `GET /collaborators/lookup` revela de outro tenant só o nome): quem tem cadastro só em outro tenant entra no evento e na base deste com o vínculo `Coordination`, sem aceite (`ConsentAcceptedAt` nulo). Sem aceite, a base mostra só nome e CPF; o aceite é registrado quando a pessoa se inscreve pelo link ou preenche o cadastro. Os dados da pessoa não mudam.
- **Histórico das salas** (decisão de 25/11/2026): `event_room_history` (`ITenantOwned`, só inclusão) registra, campo a campo, a criação da sala e tudo o que muda depois: dados e vagas da sala, exclusão, entrada e saída de pessoas (pelo número digitado) e mudanças de nome, CPF, função, presença, alocação e observação de quem está nela. Guarda os textos do momento (número da sala, nome e CPF da pessoa, quem fez: usuário, "Link de inscrição" ou "Sistema"). É gravado por `RoomHistoryRecorder` (interceptor de `SaveChanges` em `Infrastructure/Persistence/`), na mesma transação, para nenhum caminho ficar de fora; handlers não gravam histórico à mão. Sem chave para a sala (sobrevive à exclusão); sai junto com o evento, que só é excluído vazio. Leitura em `GET /events/{id}/rooms/{roomId}/history`, para todos da empresa.
- **Favoritos e funções de interesse** (decisão de 25/11/2026): `tenant_collaborators` guarda até três funções em ordem (`PreferredRoleId`, `SecondRoleId`, `ThirdRoleId`, sem repetir) e `IsFavorite` (por empresa; `PUT /collaborators/{id}/favorite`, idempotente). **Interesse não é função no evento:** na inscrição pelo link, quem não é favorito entra sem função e o interesse é mostrado à coordenação (`preferredRoles` da equipe, lido do vínculo). Favorito ocupa a primeira vaga aberta seguindo as suas opções (`EventVacancies`: salas em ordem de número, depois vagas sem sala) e já fica alocado; sem vaga em nenhuma, entra como os demais. Vaga só existe onde foi definida: `event_room_positions` ou `event_positions` (vagas sem sala, ex.: Volante; `GET/PUT /events/{id}/positions`, lista completa com `expectedVersion` do evento). A ocupação é serializada por evento com `AppDbContext.LockEventAsync` (trava consultiva na transação); a coordenação pode exceder vagas manualmente. A resposta pública não revela se a pessoa é favorita nem a vaga.
- **Logs:** enriquecidos com `TenantId` além de `UserId`.
- **Testes obrigatórios:** teste de metadados que falha se entidade de negócio não for `ITenantOwned` com filtro `"Tenant"` (exceções listadas: Identity, `tenants`, `collaborators`, `user_tutorials`); todo slice novo tem teste em que outro tenant recebe 404 e o banco permanece inalterado. `ApiFixture` oferece clientes por tenant e papel.

Mudanças nestas regras devem ser justificadas junto da alteração correspondente. Se uma tarefa exigir exceção, registrar alcance e razão; não criar arquitetura paralela silenciosamente.
