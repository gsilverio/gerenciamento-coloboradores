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
- **Banco atual: SQLite** (`Microsoft.EntityFrameworkCore.Sqlite`), por decisão do responsável em 09/11/2026, para simplificar a primeira etapa. PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL`) é o destino quando houver necessidade de escala. Regras específicas de cada provedor estão nas seções 11, 12 e 16; código fora de `Infrastructure/Persistence/` não depende do provedor.
- Fixar versões do SDK (`global.json`), pacotes e ferramenta `dotnet-ef` (`dotnet-tools.json`). Não usar versões flutuantes nem atualizar major automaticamente.
- **Autenticação: ASP.NET Core Identity com bearer token nativo** (decisão de 11/11/2026), detalhada na seção 20. Sem papéis nesta etapa: todo usuário autenticado tem acesso total. Sem cadastro público de usuários nem recuperação de senha; usuários são criados pelo desenvolvedor via endpoint de provisionamento. O "Trabalhe Conosco" (decisão de 16/11/2026) é cadastro público na **base de colaboradores**, não cria usuário nem dá acesso ao sistema (seção 20).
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
- **SQLite (atual):** enums persistidos como **texto com o nome do membro C#** (`HasConversion<string>()`), tamanho máximo explícito e `CHECK` constraint listando os membros válidos (gerado a partir de `Enum.GetNames`). Convenção centralizada em `Infrastructure/Persistence/EnumColumnExtensions.cs`. Renomear membro exige migration de dados.
- **PostgreSQL (destino):** ao migrar, todo enum passa a tipo `ENUM` nativo, registrado em `Infrastructure/Persistence/PostgresEnums.cs` (`MapEnum<T>` em `UseNpgsql`), tipo e labels em **snake_case** (`attendance_status`, `present`). Novos valores exigem migration via EF CLI (`ALTER TYPE ... ADD VALUE`).
- A troca de provedor é uma tarefa própria: novas migrations geradas pelo EF CLI para o provedor de destino e migração dos dados existentes; não reaproveitar migrations de SQLite no PostgreSQL.

## 12. EF Core e migrations

- `AppDbContext` em `Infrastructure/Persistence/`; mapeamentos em `IEntityTypeConfiguration<T>` em `Configurations/`, aplicados pelo assembly. Sem atributos de EF nas entidades do domínio.
- **Tabelas** em **snake_case** via `ToTable(...)` (`employees`, `employee_contracts`).
- **Colunas** em **PascalCase**, alinhadas às propriedades C# (`HasColumnName` só em exceção documentada). Não misturar snake_case nas colunas.
- SQL textual cita identificadores (`"DepartmentId"`) e é sempre parametrizado.
- `decimal` com precisão explícita para valores monetários (salário). Configurar nullability, tamanho de strings, FKs, índices únicos (ex.: CPF) e comportamento de exclusão explicitamente; sem cascade delete que apague histórico.
- **SQLite:** `DateTimeOffset` é persistido como binário UTC (`DateTimeOffsetToBinaryConverter`, convenção global no `AppDbContext`) para permitir ordenação e comparação no banco; `DateOnly` como texto ISO. Busca textual sem acento/caixa usa coluna normalizada (`Normalized*`) mantida pelo domínio, não funções do provedor. Connection string relativa (`Data Source=App_Data/...`) é resolvida a partir do content root; arquivos `.db` não são versionados.
- Violações de unicidade concorrentes (checagem prévia no handler + índice único) são traduzidas para 409 por `DbUpdateException.IsUniqueConstraintViolation()` em `Infrastructure/Persistence/`.
- Leituras com `AsNoTracking`, projeção, filtros e paginação antes de materializar. Sem lazy loading e sem N+1.
- Edições concorrentes usam token de concorrência e versão esperada pelo cliente; `DbUpdateConcurrencyException` vira 409.
- Edições concorrentes usam coluna `Version` (`Guid`, UUID v7) como `IsConcurrencyToken()`, renovada pelo domínio a cada alteração — funciona igual em SQLite e PostgreSQL.
- **Toda migration é criada via EF CLI:**

```bash
dotnet ef migrations add <NomeMigration> --project GestaoColaboradores.Api --context AppDbContext --output-dir Infrastructure/Migrations
```

- **Aplicação automática em runtime** — `ApplyMigrationsAsync()` em `Program.cs` executa `Database.MigrateAsync()` na subida da API; falha de migration impede a inicialização. Não usar `EnsureCreated`.
- Sem seed automático de dados de negócio; fixtures de teste só em bancos descartáveis. **Exceção autorizada em 09/11/2026:** catálogo inicial de funções extraído da planilha de organização, declarado em `Infrastructure/Persistence/Seeds/StaffRoleSeed.cs` (`HasData`, IDs fixos) e aplicado uma única vez pela migration `AddStaffAllocationAndSeedRoles`, que insere apenas nomes ainda inexistentes. Não estender a eventos ou colaboradores.
- **Banco local preservado entre execuções:** o arquivo SQLite de desenvolvimento (`App_Data/`) guarda dados reais de uso. Depois que uma migration foi commitada, mudanças de esquema são sempre migrations novas e aditivas — proibido regerar migrations já commitadas, apagar o arquivo do banco ou limpar registros que não foram criados pela própria verificação. Migrations com dados devem tolerar registros já existentes e ser validadas numa cópia do banco antes de aplicar.

## 13. Identificadores (UUID v7)

- **Toda geração de `Guid` usa `Guid.CreateVersion7()`** — nunca `Guid.NewGuid()`. Inclusive em testes (ou `Guid.Empty` quando determinístico).
- IDs externos (ex.: `sub` do provedor de identidade) são persistidos como vieram.
- Coluna `uuid` no PostgreSQL; texto no SQLite (convenção do provedor).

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
- xUnit + `WebApplicationFactory` contra o **mesmo provedor de produção**, com as migrations da aplicação; cada teste simula a chamada HTTP completa e asserta dados persistidos, não só o status. Enquanto o provedor for SQLite: arquivo SQLite temporário por fixture (não `:memory:` nem EF InMemory). Ao migrar para PostgreSQL: Testcontainers.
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
3. `AppDbContext` direto, consulta com projeção/paginação, tabela snake_case, colunas PascalCase, enums como texto com CHECK (SQLite) / `ENUM` nativo (PostgreSQL).
4. Contrato com enums PascalCase, OpenAPI com dropdown, `WithSummary`/`WithDescription` pt-BR.
5. Histórico na mesma transação quando a alteração for relevante; nenhum dado pessoal em log.
6. Teste de integração contra o provedor real (SQLite temporário hoje) assertando dados.
7. Build Release sem warnings; README/documentação atualizados.

## 20. Autenticação e segurança (decisão de 11/11/2026)

- **ASP.NET Core Identity** (`AddIdentityCore` + `AddSignInManager`), sem `MapIdentityApi` (expõe registro público e recuperação por e-mail). `AppUser : IdentityUser<Guid>` fica em `Infrastructure/Identity/` por depender do Identity; IDs com `Guid.CreateVersion7()`. `AppDbContext` herda de `IdentityUserContext<AppUser, Guid>` (sem tabelas de papéis); tabelas `users`, `user_claims`, `user_logins`, `user_tokens` (snake_case), colunas PascalCase. Ao introduzir papéis, migrar para `IdentityDbContext` com tabelas `roles`, `user_roles` e `role_claims`.
- **Sem papéis** nesta etapa: a fallback policy exige usuário autenticado em toda rota; só login, renovação, provisionamento, health checks, OpenAPI e o "Trabalhe Conosco" (`POST /collaborators/sign-up` e `GET /collaborators/sign-up/roles`, este só com id e nome das funções) usam `AllowAnonymous`. Rota nova nasce protegida.
- **Tokens** (bearer nativo, `IdentityConstants.BearerScheme`, protegidos pelo Data Protection):
  - access token curto (`Authentication:AccessTokenLifetime`, padrão 15 min), devolvido no corpo e enviado em `Authorization: Bearer`;
  - refresh token (`Authentication:RefreshTokenLifetime`, padrão 7 dias) **apenas** no cookie `__Secure-gc.refresh` (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/v1/auth`), nunca no corpo; renovado a cada uso;
  - revogação pelo **security stamp**: logout, troca de senha e desativação (`IsActive = false`) invalidam todos os refresh tokens do usuário; o access token expira em até 15 min.
- Chaves do Data Protection persistidas em `App_Data/keys` (volume em contêiner); sem isso, todo reinício invalida as sessões.
- **Login:** `CheckPasswordSignInAsync` com lockout (5 falhas → 15 min); resposta única "E-mail ou senha inválidos." para usuário inexistente, inativo, bloqueado ou senha errada; usuário inexistente também passa por verificação de hash fictício para não revelar existência pelo tempo de resposta.
- **Senha:** mínimo de 12 caracteres sem exigência artificial de símbolos; validador recusa senhas comuns e senhas que contenham o e-mail. `MustChangePassword` bloqueia no servidor toda rota além de `me`, `change-password` e `logout`.
- **Provisionamento de usuários:** `POST /api/v1/users`, sem login, exige o header `X-Provisioning-Key` igual a `Provisioning:Key` (segredo fora do Git, comparação em tempo constante). Sem chave configurada o endpoint responde 404. Usuários nascem com `MustChangePassword = true`.
- **Cadastro público "Trabalhe Conosco"** (decisão de 16/11/2026): grava apenas na base de colaboradores (`collaborators`, sem vínculo com evento), com aceite obrigatório do uso dos dados (`ConsentAcceptedAt`). Não devolve dados; CPF já cadastrado responde 409 sem sobrescrever (atualização só pela coordenação). Anti-robô: política `auth` de rate limiting e campo-armadilha `website`, cujo preenchimento descarta o envio com a mesma resposta de sucesso. A listagem da base é protegida. O vínculo ao evento copia nome e CPF para a alocação e guarda `CollaboratorId`.
- **Rate limiting** nativo por IP: política `auth` (login, renovação, provisionamento, cadastro público) e limite global. O IP vem de `ForwardedHeaders` apenas de proxies listados em `Security:KnownProxies`/`KnownNetworks`.
- **Cabeçalhos:** `X-Content-Type-Options`, `Referrer-Policy: no-referrer`, `X-Frame-Options: DENY`, CSP `default-src 'none'; frame-ancestors 'none'` nas respostas da API e `Cache-Control: no-store` nas rotas de autenticação, usuários e base de colaboradores. Swagger UI e `/openapi/v1.json` são públicos (decisão de 11/11/2026; desligáveis com `ApiDocumentation:Enabled=false`), mas as rotas documentadas continuam protegidas: testá-las exige **Authorize → Bearer** com o token do login. Sem `EnablePersistAuthorization` (guardaria o token no `localStorage`).
- **Logs:** apenas `UserId`; nunca e-mail, senha, token ou chave de provisionamento.
- **Deploy:** imagem única (`Dockerfile` na raiz) com a API servindo o build do frontend na mesma origem; páginas do frontend recebem a CSP do build mais `frame-ancestors 'none'` por cabeçalho (manter `SecurityExtensions` e `vite.config.ts` alinhados). Dados em volume `/app/App_Data`; porta publicada só em `127.0.0.1`, com exposição pela internet via túnel.
- **Testes:** `ApiFixture.CreateClient()` devolve cliente autenticado; testes de segurança usam host próprio quando precisam de limites diferentes.

Mudanças nestas regras devem ser justificadas junto da alteração correspondente. Se uma tarefa exigir exceção, registrar alcance e razão; não criar arquitetura paralela silenciosamente.
