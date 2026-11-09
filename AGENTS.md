# Orientações do repositório

Antes de planejar, implementar ou revisar o backend, leia integralmente e siga [.codex/arquitetura-backend.md](.codex/arquitetura-backend.md). Antes de planejar, implementar ou revisar o frontend, leia integralmente e siga [.codex/arquitetura-frontend.mdc](.codex/arquitetura-frontend.mdc). Esses arquivos são a fonte única das regras arquiteturais; não duplique decisões aqui.

O Claude Code usa [.claude/CLAUDE.md](.claude/CLAUDE.md). As regras em `.claude/rules/` são espelhos gerados das fontes acima: ao alterar uma regra em `.codex`, execute `pwsh -File .claude/scripts/sync-architecture.ps1` e confira com `-Check`.

Decisões visuais e de UX seguem a skill [ui-ux-pro-max](.claude/skills/ui-ux-pro-max/SKILL.md) e seu [contexto do projeto](.claude/skills/ui-ux-pro-max/references/project-context.md).

## Documentação

- `docs/`: requisitos, decisões de arquitetura e planejamento.
- `.codex/`: regras de arquitetura (fonte única).
