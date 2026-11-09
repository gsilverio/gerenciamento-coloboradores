# Gestão de Colaboradores

Comunique-se em pt-BR; mantenha identificadores de código em inglês.

## Arquitetura

- Antes de planejar, implementar ou revisar backend, leia integralmente `rules/arquitetura-backend.md` nesta pasta. Para frontend, leia `rules/arquitetura-frontend.md`. Em tarefas que cruzem as duas áreas, leia ambas.
- As regras são espelhos gerados de `.codex/arquitetura-backend.md` e `.codex/arquitetura-frontend.mdc` (fonte única). Edite a origem e execute `pwsh -File .claude/scripts/sync-architecture.ps1` a partir da raiz; use `-Check` para verificar divergências. Não edite os espelhos.
- Backend: `GestaoColaboradores.Api/` (.NET 10, Minimal APIs, EF Core, SQLite — PostgreSQL quando escalar). Frontend: `gestaocolaboradores-webapp/` (React, TypeScript, Vite, Tailwind 4). Não criar outra aplicação ou arquitetura paralela.

## Interface

- Use a skill `ui-ux-pro-max` para estrutura visual, componentes, responsividade e UX. Leia primeiro `.claude/skills/ui-ux-pro-max/references/project-context.md`.

## Verificação e entrega

- Backend: `dotnet build GestaoColaboradores.Api -c Release` sem warnings; testes de integração dos slices afetados.
- Frontend: em `gestaocolaboradores-webapp/`, `npm ci`, `npm run build` e `npm run lint`; conferir teclado e largura de celular quando houver mudança de interface.
- Não versionar dependências instaladas, builds, logs, configurações locais ou credenciais.
- Commit/push somente quando solicitado. Ao concluir, informe alterações, validações e limitações concretas.
