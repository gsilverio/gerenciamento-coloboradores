# gestaocolaboradores-webapp

Frontend do Gestão de Colaboradores: React 19, TypeScript estrito, Vite e Tailwind CSS 4. Regras em [`.codex/arquitetura-frontend.mdc`](../.codex/arquitetura-frontend.mdc).

## Requisitos

- Node 24.15+ (ver `.nvmrc`).

## Comandos

```bash
npm ci          # instalação reproduzível pelo lockfile
npm run dev     # http://localhost:5173
npm run build   # checagem de tipos + build de produção
npm run lint    # oxlint (inclui rules-of-hooks)
```

## API

Em desenvolvimento, `/api` é encaminhado pelo proxy do Vite para `http://localhost:5080` (perfil `http` da API); defina `API_PROXY_TARGET` para usar outra instância. Para outra origem, defina `VITE_API_BASE_URL` (ver `.env.example`); nunca coloque segredos em variáveis `VITE_*`.

## Autenticação

O login fica em `/login`; as demais rotas exigem sessão e, no primeiro acesso, a troca da senha inicial (`/change-password`). O access token vive só em memória (`src/services/session.ts`); ao recarregar a página, a sessão é recuperada pelo cookie HttpOnly de refresh, que o JavaScript não lê. Em 401, o cliente HTTP renova uma única vez e repete a requisição; se a renovação falhar, volta ao login.

O build de produção injeta uma Content-Security-Policy restritiva em `index.html` (`vite.config.ts`). Quem servir o `dist/` deve enviar também `frame-ancestors 'none'` (ou `X-Frame-Options: DENY`) por cabeçalho HTTP.

## Estrutura

- `src/features/{feature}/` — páginas, componentes, hooks, serviços e tipos de cada fluxo.
- `src/features/auth/` — login, troca de senha, escolha e troca de empresa (`/select-tenant`), sessão (`AuthProvider`, `RequireAuth`) e nomes dos papéis.
- `src/features/tenant-members/` — usuários da empresa ativa (`/users`, Responsável e Administrador).
- `src/features/platform/` — administração da plataforma (`/platform/tenants` e `/platform/users`, administrador da plataforma).
- `src/features/events/` — eventos e colaboradores do evento; `src/features/roles/` — catálogo de funções.
- `src/features/collaborators/` — Trabalhe Conosco (rota pública `/c/:code`, link gerado na base; os endereços antigos `/t/:slug/trabalhe-conosco` e `/trabalhe-conosco` mostram link inválido) e base de colaboradores.
- `src/features/event-registration/` — inscrição pública em evento (`/i/:code`) e diálogo do link na gestão do evento.
- `src/features/tutorial/` — tutorial guiado (`driver.js`) por tela; roteiros em `tours.ts`, alvos marcados com `data-tour`.
- `src/components/` — componentes compartilhados (`AppLayout`, `PagedDataGrid`, `EditableCell`, `DatePicker`, `ConfirmDialog`, `FormField`, `ErrorAlert`) e kit Metronic em `data-grid/` e `ui/`.
- `src/services/http.ts` — cliente Axios único com normalização de ProblemDetails, rede, timeout e cancelamento.
- `src/hooks/` — consultas canceláveis/paginadas (`useRemote`, `usePagedRemote`) e `useDebouncedValue`.
- `src/types/` — contratos compartilhados (`Page<T>`, `ApiError`).
- Tokens visuais em `@theme` (`src/index.css`); paleta atual é provisória.
