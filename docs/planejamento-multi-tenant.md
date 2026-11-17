# Planejamento — Multi-tenant com usuários entre tenants

Status: implementado (fases 0 a 7, 16–17/11/2026); decisões confirmadas em 16/11/2026, etapas na §10. Concluídas: Fase 0 (regras), Fase 0.5 (PostgreSQL, ver `docs/migracao-postgresql.md`) Fase 1 (modelo de tenancy, filtro global, migration `AddTenancy`) e Fase 2 (tenant no token conferido no banco a cada requisição, `switch-tenant`, `me` com tenants, renovação por aba). Fase 3 (gestão de membros da empresa ativa): inclusão, papel e situação (`PUT /tenant/members/{id}`), redefinição de senha de usuário exclusivo (`POST /tenant/members/{id}/password-reset`) e regra do último Owner com trava do tenant. Parte da Fase 4: criação de empresa com o primeiro Owner, inclusão de usuário pela plataforma, papel no token, provisionamento só de administradores da plataforma. Fase 4 concluída em 17/11/2026: edição e (des)ativação de empresa, usuários com vínculos de todas as empresas, desativação global, administração da plataforma, senha provisória de qualquer usuário e alteração de vínculo em qualquer empresa (API e telas `/platform/tenants` e `/platform/users`). Fase 7 concluída em 17/11/2026: varredura de isolamento em todas as rotas de negócio (`Tenancy/RouteIsolationTests`, além de `TenancyTests`), auditoria de `IgnoreQueryFilters`/SQL cru (só em `Infrastructure/Tenancy` e `Features/Platform`, com travas `FOR UPDATE`), consultas à tabela global `collaborators` sempre a partir do vínculo (exceto a busca por CPF do cadastro público), logs só com ids, `Cache-Control: no-store` em toda a API, README e guia de deploy atualizados. Pendente fora das fases: transferência de `OwnerTenantId` dos colaboradores (depende da edição de dados da pessoa, ainda inexistente). Fase 5 (17/11/2026): "Trabalhe Conosco" por slug (`GET /public/{slug}`, `GET /public/{slug}/sign-up/roles`, `POST /public/{slug}/collaborators/sign-up`), rotas antigas e `UseDefaultTenant` removidos, tela `/t/:slug/trabalhe-conosco` com o nome da empresa no aceite, `/trabalhe-conosco` redirecionando para `coordenacao-yuri` no frontend e atalho removido do login. Fase 6 (17/11/2026): frontend multi-tenant com id da empresa por aba no `sessionStorage`, `/select-tenant`, seletor no cabeçalho, `/users` e `/platform/tenants`

**Primeiro administrador da plataforma em produção:** os usuários atuais viraram Owners da Coordenação Yuri e nenhum é administrador da plataforma. Para promover um deles (depois de atualizar a aplicação), rode no banco e peça para ele entrar de novo:

```sql
UPDATE "users" SET "IsPlatformAdmin" = TRUE WHERE "NormalizedEmail" = UPPER('email@do.usuario');
```

Ou crie um administrador separado com `scripts/provision-users.ps1` (e-mail ainda não cadastrado).

## 1. Objetivo e decisão de modelo

Atender várias empresas (tenants) na **mesma aplicação e no mesmo banco**, em vez de subir um contêiner por cliente. Um usuário pode pertencer a mais de um tenant com o mesmo login.

| Modelo | Por que não / por que sim |
|---|---|
| Contêiner por cliente | N deploys, N bancos, N migrations, N backups; usuário em dois clientes precisa de duas contas. Descartado. |
| Banco por tenant | Isolamento forte, mas migrations, backup e conexões por tenant; login global exige um banco central extra. Descartado nesta etapa. |
| **Banco compartilhado + `TenantId` + filtro global do EF** | Um deploy, uma migration, isolamento garantido na infraestrutura e não em cada handler. **Escolhido.** |

Princípio: **falhar fechado**. Requisição sem tenant resolvido não enxerga nenhum dado de negócio.

## 2. Decisões confirmadas (16/11/2026)

| # | Decisão | Confirmado |
|---|---|---|
| D1 | Base de colaboradores | **Pessoa global, compartilhada entre tenants** (um cadastro por CPF no sistema todo). Cada tenant só vê as pessoas vinculadas a ele. Detalhes em §3.1. |
| D1a | Quem edita os dados da pessoa | **Só o tenant que cadastrou** (`OwnerTenantId`). Os demais leem e editam apenas o próprio vínculo. |
| D1b | Como outro tenant passa a ter acesso | **A própria pessoa se cadastra no "Trabalhe Conosco" daquele tenant**: CPF existente cria o vínculo e o aceite para o novo tenant, sem sobrescrever os dados. Sem busca por CPF e sem compartilhamento manual. |
| D1c | Relação entre tenants | **Empresas independentes**: nenhum tenant descobre que a pessoa está em outro. |
| D2 | Catálogo de funções | Por tenant; tenant novo recebe **cópia** do catálogo inicial e edita livremente. |
| D3 | Quem cria tenants | Só o administrador da plataforma, já com o primeiro Owner. `POST /users` (chave de provisionamento) cria só administradores da plataforma. |
| D4 | Papéis por tenant | `Owner`, `Admin`, `Member`. Member opera eventos/colaboradores/funções; Admin também gerencia usuários do tenant; Owner também gerencia Admins e o tenant e não pode ser removido se for o último. |
| D5 | Inclusão de usuários | E-mail + senha inicial com troca obrigatória; e-mail já existente só ganha o vínculo. Sem e-mail transacional. Na empresa ativa, Owner inclui qualquer papel e Admin inclui só `Member`. |
| D9 | Papéis no token | Token leva tenant e papel (o cliente lê direto); o servidor confere no banco a cada requisição e o banco prevalece. |
| D6 | Tenant na URL da área logada | Não. Tenant ativo vai no token; slug só no "Trabalhe Conosco". |
| D7 | PostgreSQL | **Antes do multi-tenant** (Fase 0.5): a migration de tenancy já nasce no PostgreSQL. |
| D8 | Tenant padrão (dados atuais) | Nome **Coordenação Yuri**, slug **`coordenacao-yuri`** (link `/t/coordenacao-yuri/trabalhe-conosco`). |

## 3. Modelo de dados

### Tabelas novas

**`tenants`** — `Domain/Tenants/Tenant.cs`
- `Id` (UUID v7), `Name` (até 120), `Slug` (único, `^[a-z0-9-]{3,40}$`), `IsActive`, `CreatedAt`, `UpdatedAt`, `Version`.
- Tenant inativo: ninguém entra nele; "Trabalhe Conosco" responde 404.

**`tenant_memberships`** — `Domain/Tenants/TenantMembership.cs`
- `Id`, `TenantId` (FK), `UserId` (FK para `users`, só a identidade no domínio), `Role` (`TenantRole`: texto + CHECK), `IsActive`, `CreatedAt`, `UpdatedAt`, `Version`.
- Índice único `(TenantId, UserId)`; índice `(UserId)`.
- Não implementa o filtro de tenant: é consultada por usuário (login, troca) e por tenant (gestão).

### Alterações em tabelas existentes

| Tabela | Mudança |
|---|---|
| `users` (`AppUser`) | `+ IsPlatformAdmin` (bool). Continua global: e-mail único, senha única, `IsActive` global. |
| `collaborators` | **Continua global** (sem filtro de tenant): `+ OwnerTenantId`; CPF segue único no sistema todo. `PreferredRoleId` e `ConsentAcceptedAt` saem daqui e vão para o vínculo (§3.1). |
| `tenant_collaborators` (nova) | Vínculo pessoa × tenant, com filtro de tenant (§3.1). |
| `staff_roles` | `+ TenantId`; único `NormalizedName` → `(TenantId, NormalizedName)`. |
| `events` | `+ TenantId`; índices `(TenantId, Date)`, `(TenantId, NormalizedName)`. |
| `event_staff_members` | `+ TenantId` (redundante com o evento, de propósito: o filtro não depende de join). |

### 3.1 Colaborador compartilhado

- **`Collaborator` (global)**: dados da pessoa (nome, CPF, telefone, endereço, observação do cadastro) e `OwnerTenantId`, o tenant que fez o primeiro cadastro e responde pelos dados.
- **`TenantCollaborator`** (`tenant_collaborators`, `ITenantOwned`): `TenantId`, `CollaboratorId`, `PreferredRoleId` (função do catálogo **deste** tenant), `ConsentAcceptedAt` (aceite dado a **este** tenant), `Source` (`SignUp`, `Migration`), `CreatedAt`, `Version`. Único `(TenantId, CollaboratorId)`.
- **Leitura**: toda consulta da base parte de `tenant_collaborators` (filtrada) e junta a pessoa. Pessoa sem vínculo com o tenant ativo não existe para ele (404).
- **Edição dos dados da pessoa**: só quando `OwnerTenantId` = tenant ativo; outros recebem 403 com mensagem clara ("cadastro mantido por outra empresa"). Alteração vale para todos os vinculados. Histórico de alteração na mesma transação (regra §14).
- **Edição do vínculo** (função de interesse): qualquer tenant vinculado, só no próprio vínculo.
- **"Trabalhe Conosco" do tenant X**:
  - CPF novo → cria a pessoa (`OwnerTenantId = X`) e o vínculo com X.
  - CPF já existente sem vínculo com X → cria **só o vínculo** com o aceite para X; dados enviados não sobrescrevem a pessoa. Resposta **igual** à de cadastro novo (não revela que o CPF existia em outra empresa).
  - CPF já vinculado a X → 409, como hoje.
- **Alocação em evento**: "Vincular da base" só oferece pessoas vinculadas ao tenant ativo; a alocação continua copiando nome e CPF.
- **Tenant dono desativado**: a plataforma transfere `OwnerTenantId` para outro tenant vinculado (ação de suporte); sem isso os dados ficam só leitura.
- **Desvincular** (pedido de exclusão LGPD feito a um tenant): remove o vínculo daquele tenant; a pessoa global só é removida/anonimizada quando não restar vínculo nem alocação.

### Domínio

- `Domain/Tenants/ITenantOwned.cs`: `Guid TenantId { get; }`, implementada por `TenantCollaborator`, `StaffRole`, `Event`, `EventStaffMember`. `Collaborator` é global e é lido sempre através do vínculo.
- Factories recebem o tenant explicitamente: `Event.Create(tenantId, name, date, location, now)`. O domínio continua sem depender de `HttpContext`.
- Referências entre agregados (`RoleId`, `CollaboratorId`, `EventId`) são validadas pelo handler com consulta filtrada; id de outro tenant resulta em "não encontrado".
- Endurecimento opcional (posterior): chave alternativa `(TenantId, Id)` e FKs compostas para o banco recusar referência cruzada.

## 4. Resolução do tenant na requisição

```text
Requisição → Autenticação (bearer) → TenantResolutionMiddleware → Autorização → Endpoint → Handler → AppDbContext (filtro)
```

- **`ITenantContext`** (scoped, `Infrastructure/Tenancy/`): `TenantId?`, `Role?`, `IsPlatformAdmin`, `HasTenant`. Definido uma única vez por requisição (segunda definição lança exceção, é bug).
- **`TenantResolutionMiddleware`**: lê a claim `gc:tenant_id` e **confirma no banco** que o vínculo e o tenant continuam ativos (consulta por índice). Vínculo removido perde acesso na hora, sem esperar o access token expirar. Resultado vira `ITenantContext`.
- **Filtro global** em `AppDbContext` (filtro nomeado do EF Core 10, `"Tenant"`), aplicado a todo `ITenantOwned` por convenção no `OnModelCreating`: `e.TenantId == tenantContext.TenantId`. Sem tenant, compara com `Guid.Empty` e não retorna nada.
- **Guarda na gravação** (`SaveChangesInterceptor`): entidade `ITenantOwned` adicionada ou alterada com `TenantId` diferente do tenant atual lança exceção (bug, não regra de negócio).
- `IgnoreQueryFilters` / SQL cru: **proibidos** fora de `Infrastructure/Tenancy/` e dos slices de plataforma listados na regra de arquitetura.
- `AppDbContextFactory` (design time) usa um `ITenantContext` vazio.
- Serilog: enriquecer logs com `TenantId` (além de `UserId`).

## 5. Identidade e usuários entre tenants

### Token

- `AuthTokenService.IssueAsync(user, tenantId?)` acrescenta `gc:tenant_id` e `gc:tenant_role` ao principal. Access e refresh carregam o mesmo tenant.
- `gc:platform_admin` quando `IsPlatformAdmin`.

### Fluxos

| Fluxo | Comportamento |
|---|---|
| Login | Credenciais como hoje. Com 1 vínculo ativo: token já com o tenant. Com vários: token sem tenant e o front pede a escolha. Sem vínculo e sem ser admin da plataforma: login ok, só `me`, troca de senha, logout. |
| `POST /auth/switch-tenant` `{ tenantId }` | Confere vínculo ativo, emite novo par (access no corpo, refresh no cookie). Tenant de que não participa → 403 com mensagem genérica. |
| `POST /auth/refresh` `{ tenantId? }` | Valida o refresh como hoje e reconfere o vínculo. Aceita o tenant desejado no corpo (ver §8, várias abas). Vínculo perdido → token sem tenant. |
| `GET /auth/me` | Acrescenta `activeTenant { id, name, slug, role }`, `tenants[]` (vínculos ativos) e `isPlatformAdmin`. |

### Filtros de autorização

- `TenantRequiredFilter` (generaliza o `PasswordChangeRequiredFilter`): toda rota exige tenant ativo, exceto as marcadas `.AllowWithoutTenant()` (`me`, `switch-tenant`, `change-password`, `logout`, rotas de plataforma).
- Políticas: `TenantAdmin` (Admin/Owner), `TenantOwner`, `PlatformAdmin`. Rotas de negócio continuam exigindo só vínculo ativo (qualquer papel).
- Papéis ficam no vínculo, não nas tabelas de papéis do Identity: `AppDbContext` continua `IdentityUserContext` (atualizar o texto da regra §20, que previa migrar para `IdentityDbContext`).

### Regras de segurança entre tenants (o ponto delicado)

1. Senha, e-mail, nome e `IsActive` são **globais**. Admin de um tenant **não** altera esses dados de usuário que também participa de outro tenant — só o admin da plataforma ou o próprio usuário.
   - Motivo: admin do tenant A redefinindo a senha de alguém que também está no tenant B tomaria a conta dentro de B.
2. Admin de tenant só redefine senha de usuário que pertence **exclusivamente** ao seu tenant.
3. Listagem de membros mostra só nome, e-mail, papel e situação no próprio tenant; nunca os outros vínculos do usuário.
4. "Adicionar membro" com e-mail já existente cria o vínculo sem revelar se o e-mail pertencia a outro tenant (mesma resposta nos dois casos).
5. Remover vínculo ou rebaixar papel: efeito imediato pelo middleware; o tenant ativo do usuário removido some no próximo refresh.
6. Último `Owner` não pode ser removido, rebaixado nem desativado.
7. Desativação global (`IsActive = false`) e troca de senha seguem renovando o security stamp, como hoje.

## 6. Endpoints

### Alterados

- Todas as rotas de negócio (eventos, alocação, colaboradores, funções, import/export): **sem mudança de contrato**; passam a operar no tenant ativo.
- `POST /users` (chave de provisionamento): passa a servir só para criar o **primeiro admin da plataforma** (bootstrap). Mantém 404 sem chave configurada.

### Novos — gestão do tenant (`/api/v1/tenant/...`, política `TenantAdmin`)

| Rota | Função |
|---|---|
| `GET /tenant/members` | Lista paginada (`Page<T>`) com busca. |
| `POST /tenant/members` | `{ email, displayName?, initialPassword?, role }`: vincula usuário existente ou cria novo com troca de senha obrigatória. |
| `PUT /tenant/members/{id}` | Papel e situação, com `version`. Owner só por Owner. |
| `POST /tenant/members/{id}/reset-password` | Só se o usuário pertence apenas a este tenant (§5, regra 2). |
| `GET /tenant` / `PUT /tenant` | Nome do tenant (Owner). Slug só pela plataforma. |

### Novos — plataforma (`/api/v1/platform/...`, política `PlatformAdmin`)

| Rota | Função |
|---|---|
| `GET/POST /platform/tenants`, `PUT /platform/tenants/{id}` | Cria tenant (nome, slug, primeiro Owner), lista, renomeia e ativa/desativa (slug imutável). Criação copia o catálogo inicial de funções. |
| `GET /platform/users` | Usuários com seus vínculos (visão entre tenants). |
| `PUT /platform/users/{id}` | Desativar/reativar global, nome, admin da plataforma (sem deixar empresa sem Owner nem a plataforma sem administrador; e-mail não muda). |
| `POST /platform/users/{id}/password-reset` | Senha provisória + troca obrigatória, para qualquer usuário. |
| `POST /platform/tenants/{id}/members`, `PUT /platform/tenants/{id}/members/{membershipId}` | Incluir e alterar papel/situação de vínculo em qualquer tenant (suporte); vínculo é desativado, nunca apagado. |

Admin da plataforma **não** enxerga dados de negócio de um tenant sem ter vínculo nele (sem "personificação" nesta etapa).

### "Trabalhe Conosco"

- API: `GET /api/v1/public/{slug}/sign-up/roles` e `POST /api/v1/public/{slug}/collaborators/sign-up`. Slug inexistente ou inativo → 404. Rate limiting, campo-armadilha e aceite iguais aos atuais; comportamento com CPF já existente em §3.1.
- O texto do aceite passa a nomear o tenant ("autorizo **{nome do tenant}** a usar meus dados…").
- O endpoint resolve o tenant pelo slug e o define no `ITenantContext` antes do handler (filtro de endpoint em `Infrastructure/Tenancy/`).
- Rotas antigas da API sem slug: removidas na Fase 5 (frontend e API saem na mesma imagem). O link antigo da tela (`/trabalhe-conosco`) redireciona para `/t/coordenacao-yuri/trabalhe-conosco` enquanto houver links divulgados.
- `GET /api/v1/public/{slug}` devolve nome e slug da empresa para o título e o aceite.

## 7. Migração dos dados atuais

Migration aditiva `AddTenancy` (EF CLI), validada numa cópia do banco antes de aplicar (regra §12):

1. Cria `tenants` e `tenant_memberships`.
2. Insere o tenant padrão **Coordenação Yuri** / `coordenacao-yuri` com **Id fixo** (D8).
3. Adiciona `TenantId` a `staff_roles`, `events` e `event_staff_members` com valor padrão = tenant padrão; remove o default depois do preenchimento.
3a. `collaborators`: preenche `OwnerTenantId` com o tenant padrão e cria uma linha em `tenant_collaborators` por pessoa, movendo `PreferredRoleId` e `ConsentAcceptedAt` para o vínculo (`Source = Migration`); depois remove as duas colunas da tabela global.
4. Troca os índices únicos globais pelos compostos.
5. Cria vínculo `Owner` para todo usuário existente no tenant padrão.
6. `IsPlatformAdmin` do primeiro admin definido por SQL documentado ou pelo provisionamento (não automático).
7. O seed `StaffRoleSeed` (IDs fixos) passa a pertencer ao tenant padrão; tenants novos recebem cópia com IDs novos por código na criação do tenant (atualizar a exceção de seed da regra §12).

Observação SQLite: troca de índices e colunas NOT NULL faz o EF reconstruir tabelas. Testar o tempo e a integridade na cópia do banco real.

## 8. Frontend

| Item | Mudança |
|---|---|
| `features/auth/types.ts` | `CurrentUser` ganha `activeTenant`, `tenants[]`, `isPlatformAdmin`. |
| `services/session.ts` | Guarda o `tenantId` ativo **em memória**, junto do access token, e o envia no refresh. Cada aba mantém o próprio tenant mesmo compartilhando o cookie de refresh. |
| Escolha de tenant | Página `/select-tenant` após login quando há vários vínculos e nenhum ativo (caminhos em inglês, como as demais rotas). |
| `AppLayout` | Seletor de empresa no cabeçalho (só com 2+ vínculos). Trocar chama `switch-tenant`, descarta estados e volta para `/events`. |
| `features/tenant-members/` | Página `/users` (Admin+) com `PagedDataGrid`, diálogo de adicionar/editar, redefinir senha. |
| `features/platform/` | `/platform/tenants` e `/platform/users` (admin da plataforma). |
| `RequireAuth` | Ganha exigências de tenant ativo e de papel; menu esconde o que o papel não permite (servidor continua decidindo). |
| "Trabalhe Conosco" | Rota `/t/:slug/trabalhe-conosco`; serviço usa o slug; 404 amigável para slug inválido. |
| Regra de arquitetura | Remover "Sem administração de usuários na interface" e descrever as telas acima. |

Interface segue a skill `ui-ux-pro-max` e o padrão de listagens agrupadas (DataGrid do EasyDFe).

## 9. Testes de integração

- `ApiFixture`: cria dois tenants (A e B) e oferece `CreateClient(tenant, role)`.
- **Teste de metadados**: percorre `dbContext.Model` e falha se alguma entidade de negócio não implementa `ITenantOwned` ou não tem o filtro `"Tenant"` (lista explícita de exceções: Identity, `tenants`, `tenant_memberships`). Pega entidade nova esquecida.
- **Isolamento por rota**: dado criado em A; leitura, edição, exclusão, export e referência cruzada (ex.: alocar em evento de A um colaborador de B) feitas por B → 404, e o banco assertado sem alteração.
- Identidade: login com 0/1/vários vínculos; troca para tenant sem vínculo; vínculo removido perde acesso na requisição seguinte; refresh com tenant perdido; último Owner; admin de tenant não redefine senha de usuário compartilhado; adicionar e-mail existente não revela o outro tenant.
- Público: slug inválido/inativo → 404; CPF já cadastrado por A enviado no link de B cria só o vínculo com B, não altera os dados da pessoa e responde igual a um cadastro novo; CPF repetido no mesmo tenant → 409.
- Colaborador compartilhado: B lê a pessoa vinculada mas recebe 403 ao editar dados pessoais; B edita a própria função de interesse sem afetar A; A edita os dados e B vê a alteração; pessoa sem vínculo com B → 404.
- Migração: banco com dados no esquema anterior migra tudo para o tenant padrão.

## 10. Fases e estimativa (1 dev)

Cada fase termina com build Release sem warnings e testes passando; até a Fase 2 o sistema se comporta igual ao atual com um tenant só.

| Fase | Entrega | Dias |
|---|---|---|
| 0 | Confirmar D1–D8; atualizar `.codex/arquitetura-backend.md` e `-frontend.mdc` + sync | 0,5 |
| 0.5 | PostgreSQL (antecipado pela D7): provedor, enums nativos, migrations novas, migração dos dados do SQLite, Testcontainers | 3–5 |
| 1 | `Tenant`, `TenantMembership`, `ITenantOwned`, `TenantId` nas 4 entidades, filtro global, interceptor, migration `AddTenancy`, teste de metadados | 3 |
| 2 | Tenant no token, middleware, `switch-tenant`, `me`, refresh com tenant, filtros/políticas, logs com `TenantId` | 4 |
| 3 | Gestão de membros do tenant + regras da §5 | 3 |
| 4 | Plataforma: tenants, usuários, vínculos, bootstrap pelo provisionamento, cópia do catálogo de funções | 2,5 |
| 5 | "Trabalhe Conosco" por slug + redirecionamento temporário | 1,5 |
| 6 | Frontend (sessão, escolha/troca, membros, plataforma, cadastro público) | 5–6 |
| 7 | Varredura de isolamento em todas as rotas, revisão de segurança, README/docs | 2–3 |
| | **Total** | **25–29,5** (inclui ~1 dia do colaborador compartilhado) |

## 11. Riscos e mitigação

| Risco | Mitigação |
|---|---|
| Vazamento entre tenants por query sem filtro | Filtro global + proibição de `IgnoreQueryFilters`/SQL cru + teste de metadados + testes de isolamento. |
| Referência cruzada (id de outro tenant) | Validação pelo handler com consulta filtrada; FKs compostas como endurecimento posterior. |
| Tomada de conta via admin de outro tenant | Dados de credencial globais só pela plataforma ou pelo próprio usuário (§5). |
| Abas com tenants diferentes | Tenant ativo em memória por aba e enviado no refresh. |
| Migration lenta/quebrada no SQLite | Validar na cópia do banco real; backup antes (pasta `backups/`). |
| Concorrência de escrita no SQLite com mais clientes | Resolvido pela Fase 0.5 (PostgreSQL antes da tenancy). |
| Tenant editando dados de pessoa cadastrada por outro | Edição só pelo `OwnerTenantId` (§3.1), testada. |
| Custo contínuo de desenvolvimento | Por slice novo: `TenantId` na entidade e um teste de isolamento; o resto é automático. |

## 12. Fora do escopo desta etapa

Autocadastro de empresas, cobrança/planos, subdomínio por tenant, convite e recuperação de senha por e-mail, SSO, personalização visual por tenant, personificação pelo admin da plataforma, Row-Level Security do PostgreSQL, integração do WhatsApp por tenant (quando vier: configuração por tenant e custo registrado por tenant a partir do webhook).
