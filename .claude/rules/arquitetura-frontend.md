---
paths:
  - "gestaocolaboradores-webapp/**/*"
  - ".codex/arquitetura-frontend.mdc"
---

<!-- Gerado de .codex/arquitetura-frontend.mdc. Nao editar este espelho; executar .claude/scripts/sync-architecture.ps1. -->

# Regras de arquitetura do frontend — Gestão de Colaboradores

Adaptado das regras de frontend da horta comunitária, removendo o domínio específico daquele projeto. O projeto de referência não é dependência; seus nomes e caminhos não se aplicam aqui.

## 1. Escopo e stack

- React 19, TypeScript estrito, Vite e Tailwind CSS 4 em `gestaocolaboradores-webapp/`. Não criar uma segunda aplicação.
- Consumir a API HTTP do backend. Regras de integridade, autorização, persistência, histórico e cálculos permanecem no servidor, conforme `arquitetura-backend.md`.
- Dependências base: Axios (cliente HTTP), React Router (navegação), Lucide (ícones). Não adicionar estado global, cache de servidor, biblioteca visual, biblioteca de formulários ou gerador de clientes sem necessidade concreta documentada.
- **Listagens usam o DataGrid do Metronic** (decisão de 09/11/2026), com TanStack Table em paginação manual (`manualPagination`, `rowCount` = `totalCount` da API). Componentes Metronic ficam em `src/components/data-grid/` e `src/components/ui/` (Radix + `class-variance-authority` + `tailwind-merge`); **a referência é o EasyDFe** (`EasyDFe/easydfe-webapp/src/components/data-grid` e `ui`), copiada com o mínimo de adaptação (imports de tipo, `rowClassName`/Enter por linha, variante `light` sem CSS do tema) e os tokens shadcn do EasyDFe declarados no `@theme`. A composição das telas segue as listagens do EasyDFe (`PagedDataGrid`: barra única com busca, contagem, legenda, botão "Atualizar" e "Colunas"; cabeçalho `DataGridColumnHeader`, colunas redimensionáveis/fixáveis/móveis salvas por navegador, paginação). Trazer só os componentes efetivamente usados. Diálogos, selects e menus reutilizam esses mesmos componentes em vez de implementações próprias.
- Fixar versões das dependências diretas e do Node, versionar o lockfile e documentar instalação com `npm ci`. Não atualizar majors automaticamente.
- Autenticação por bearer token (decisão de 11/11/2026, ver `arquitetura-backend.md` §20): o access token fica **somente em memória** (módulo `src/services/session.ts`, junto da renovação compartilhada), nunca em `localStorage`/`sessionStorage`/cookies legíveis; o refresh token é cookie `HttpOnly` gerido pelo servidor e nunca é lido pelo JavaScript. O cliente HTTP comum anexa o token, renova uma única vez por 401 (requisições concorrentes aguardam a mesma renovação) e redireciona para `/login` quando a renovação falha.
- **Multi-tenant** (decisão de 16/11/2026, `arquitetura-backend.md` §21): o tenant ativo vem do token e seu **id** fica em `src/services/session.ts` e no `sessionStorage` da aba (decisão de 17/11/2026: não é segredo, sobrevive ao F5 e some ao fechar a aba; o access token continua só em memória). O id é enviado na renovação, para que cada aba mantenha o próprio tenant; depois de um novo login sem tenant escolhido, a aba volta ao tenant que usava se ainda tiver acesso; sair limpa o id. Área logada sem slug na URL e com caminhos em inglês, como as demais rotas: `/select-tenant` quando há vários vínculos (ou nenhum) sem tenant ativo, seletor no cabeçalho do `AppLayout` (com 2+ vínculos; para o administrador da plataforma, sempre, com todas as empresas ativas, ao lado do menu "Plataforma"), `/users` (Admin/Owner, `features/tenant-members/`) e `/platform/tenants` e `/platform/users` (administrador da plataforma, `features/platform/`, com abas Empresas/Usuários; quem só administra a plataforma cai direto nela). `RequireAuth` orienta a navegação por tenant, papel e plataforma, mas quem decide é o servidor. Trocar de tenant remonta o conteúdo do `AppLayout` (descarta estados e consultas) e volta para `/events`. Papéis aparecem como Responsável (Owner), Administrador (Admin) e Membro (Member), em `features/auth/roles.ts`; no celular a navegação principal mostra só ícones, com o nome acessível. "Trabalhe Conosco" em `/c/:code` (decisão de 26/11/2026: código opaco gerado em "Link do cadastro" na base, válido por 7 dias, renovável ou trocável no `SignUpLinkDialog`), com o nome do tenant no texto do aceite, aviso de link inválido para código inexistente e de link expirado; os endereços antigos `/t/:slug/trabalhe-conosco` e `/trabalhe-conosco` só mostram link inválido. O login não tem atalho para o cadastro: cada empresa divulga o próprio link ("Copiar link do cadastro" na base de colaboradores). Proibido `dangerouslySetInnerHTML`; o build publica CSP restritiva.
- **Inscrição em evento** (decisão de 25/11/2026), em `features/event-registration/`: página pública `/i/:code` (o endereço antigo `/t/:slug/inscricao/:code` só redireciona; CPF primeiro, com o único aceite do fluxo; o cadastro completo só aparece se a API responder `SignUpRequired` e não repete o aceite, `SignUpForm.consentGiven`) e diálogo "Link de inscrição" na gestão do evento. O formulário é o `SignUpForm` do Trabalhe Conosco. Páginas públicas de cadastro ficam **fora do `AuthProvider`**: não renovam sessão nem gastam o limite de autenticação do IP.
- **Salas do evento** (decisão de 25/11/2026): a sala da pessoa é texto livre, nunca select: sem sugestões na coluna da listagem (decisão de 26/11/2026) e com sugestões das salas cadastradas só nos diálogos de incluir e editar, sem a seta do `datalist`; a linha mostra "Não cadastrada" quando a API devolve `roomUnregistered`. A aba "Salas" é lista agrupada com as vagas de cada sala; o cadastro do evento aceita salas opcionais.
- **Telas de listagem** (decisão de 26/11/2026, modelo da lista do evento), em `src/components/ListPage.tsx`: `PageHeader` com título, descrição e "Atualizar" (recarrega a tela inteira); filtros, quando houver, em `FilterCard` separado da grade, aplicados só por "Pesquisar" (ou Enter), com "Limpar" do mesmo tamanho; na barra da grade, as ações da listagem à esquerda (`actions`), busca textual imediata e "Colunas" à direita, sem o "Atualizar" da grade (`hideReload`).
- **Abas** (decisão de 26/11/2026): todas usam `src/components/Tabs.tsx` (`TabList`/`Tab` para conteúdo, `TabLinks` para rotas), no formato de ficha de pasta (cantos de cima arredondados; a ativa, branca e mais alta, cobre a linha de base e emenda no conteúdo; as demais recuadas em tom suave); setas, Home e End trocam de aba. Ordem das visualizações do evento: Lista, Salas, Por função, cada uma com as próprias ações na mesma barra (`ViewToolbar`).
- **Erros nas páginas públicas** (decisão de 25/11/2026): `PublicErrorAlert`, sem `traceId` nem detalhe da API; falha inesperada vira mensagem genérica. Erros de campo conhecidos (ex.: CPF) aparecem no próprio campo.
- **CEP** (decisão de 25/11/2026): o formulário público consulta o ViaCEP direto do navegador, em instância Axios própria (sem token; só o CEP é enviado), única origem externa liberada na CSP. O que o CEP traz fica somente leitura; CEP inexistente ou falha libera o preenchimento manual.
- **Histórico da sala**: botão em cada sala da aba Salas, diálogo só leitura com frases montadas no cliente a partir de ação, campo e valores.
- **Favoritos** (decisão de 25/11/2026): estrela na base (`aria-pressed`) e na equipe. As funções de interesse ficam em coluna própria da equipe (`InterestRoles`), aplicáveis com um clique enquanto a pessoa não tem função no evento. Cadastro pendente é identificado por selo com texto (`PendingBadge`) e fundo da linha; vínculo sem aceite, por `ConsentBadge` ("Aguardando aceite"). Vagas sem sala ficam na aba "Salas".
- **Tutorial guiado** com `driver.js` (decisão de 25/11/2026), em `features/tutorial/`: um por tela (a aba Salas do evento tem o seu, `EventRooms`, pelo `?view=rooms`; a aba Por função, só de consulta, não tem), aberto sozinho no primeiro acesso e refeito por "Ver tutorial" no menu da conta. Todo passo, menos o último, oferece "Pular tutorial", que conta como visto. A tela já vista é gravada no servidor quando a pessoa conclui ou dispensa (nunca em `localStorage`). Alvos marcados com `data-tour`; passo sem alvo visível é omitido. Título e descrição são inseridos como HTML pela biblioteca: só textos fixos do código, nunca dados da API.
- Para decisões visuais e de UX, usar a skill `ui-ux-pro-max` e seu `references/project-context.md`.

## 2. Organização por responsabilidade e fluxo

- `src/features/{feature}/` reúne páginas, componentes, hooks, serviços e tipos de um fluxo. Criar somente as pastas com consumidores reais; não espelhar as camadas do backend.
- `pages/` compõe telas e conecta hooks a componentes. `App.tsx` compõe a aplicação e as rotas, sem concentrar fluxos.
- `components/` é apresentação: dados e callbacks por props, sem chamadas HTTP. Compartilhados entre fluxos ficam em `src/components/`.
- `hooks/` coordena estado de tela, consultas e comandos pelos serviços. Não renderiza UI nem acessa Axios diretamente.
- `services/` da feature define operações HTTP e contratos, usando o cliente comum de `src/services/http.ts`. Não guarda estado nem importa páginas, componentes ou hooks.
- `types/` da feature contém tipos usados por mais de um arquivo dela; `src/types/` só para contratos realmente compartilhados (paginação, erros).
- Formatação de datas, números, CPF e moeda em funções pequenas próximas ao uso; extrair para compartilhado apenas com uso real.

```text
gestaocolaboradores-webapp/
  src/
    features/
      employees/
        pages/
        components/
        hooks/
        services/
        types/
    components/
    services/http.ts
    types/
    App.tsx
    main.tsx
```

## 3. Contratos e cliente HTTP

- Uma instância Axios comum com URL base, timeout e tratamento central de erros. Componentes/páginas não chamam `axios`/`fetch` diretamente.
- Tipos refletem o JSON real: camelCase, UUIDs como `string`, datas como `string` no transporte, enums como uniões dos valores PascalCase aceitos e campos nullable explícitos. Não inventar endpoints ou campos.
- `Page<T>` segue a API: `items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasPreviousPage`, `hasNextPage`. Seletores carregam as páginas necessárias ou oferecem busca; não assumir que a primeira página contém tudo.
- Normalizar `ProblemDetails` (status, detail, errors por campo, traceId), falhas de rede e timeout. Tratar o payload de erro como desconhecido até conferir o formato.
- Erros de campo junto aos controles, mensagem geral útil e opção de tentar novamente. Preservar `traceId` para diagnóstico. Cancelamento intencional não aparece como falha.
- Consultas recebem `AbortSignal`; cancelar ao desmontar ou mudar filtros e descartar respostas antigas.
- Configuração pública via `VITE_*` ou proxy do Vite para a API local. Variáveis `VITE_*` nunca guardam segredos.

## 4. Estado e coordenação React

- Distinguir carregamento, sucesso, vazio e erro. Dados de um filtro anterior não aparecem como resultado atualizado.
- Estado local para seleção, filtros e rascunho; estado remoto é a resposta confirmada da API. Derivar apresentação sem duplicar estado via Effects.
- Effects só sincronizam sistemas externos, com cleanup. Comandos são enviados por interação explícita, nunca por Effect. Compatível com StrictMode e regras de hooks.
- Após gravação confirmada, recarregar as consultas afetadas pela API. Não simular persistência em `localStorage`.
- Se a gravação confirmou mas a consulta posterior falhou, informar que foi salvo e oferecer recarregar.

## 5. Formulários e dados

- Formulários controlados, com estado de edição separado do contrato de envio. Converter valores apenas na fronteira HTTP. Validar formato antes do envio sem substituir as regras do servidor.
- Campo vazio representa desconhecido quando o contrato permite `null`; zero informado permanece 0. Não usar `Number('')` nem coerção por falsidade.
- Entrada e apresentação em pt-BR (`Intl.NumberFormat`, `Intl.DateTimeFormat`), moeda em BRL. Datas de calendário em `YYYY-MM-DD` sem conversão para meia-noite UTC; instantes exibidos com fuso explícito (`America/Sao_Paulo`).
- CPF, telefone e CEP: máscara apenas na apresentação/entrada; envio no formato do contrato.
- Edição envia a versão esperada observada; em 409, preservar rascunho e oferecer recarregar/revisar, nunca reenviar automaticamente.
- Bloquear envio duplo enquanto aguarda resposta.

## 6. Acessibilidade e apresentação

- HTML semântico, labels vinculados, foco visível e navegação por teclado. Elementos nativos antes de controles próprios; erros com `aria-describedby` e `aria-invalid`.
- Mensagens relevantes anunciadas com `aria-live`. Diálogos com foco inicial, restauração de foco e funcionamento por teclado. Não depender só de cor para informar situação.
- Utilizável em celular e desktop; a página não exige rolagem horizontal (tabelas podem ter rolagem interna identificada).
- Tailwind com o plugin oficial do Vite; tokens de cor/tipografia em `@theme`; `@layer`/`@apply` só para padrões realmente reutilizados. Evitar CSS paralelo que recrie o Tailwind e classes montadas dinamicamente.
- Textos para pessoas em pt-BR; identificadores e código em inglês.
- Dados pessoais exibidos apenas quando a tarefa exige; nunca registrados no console.

## 7. Qualidade e entrega

- `strict: true`, sem `any`, coerções ou non-null assertions para esconder contratos incompletos. Não silenciar erros de tipo ou de regras de hooks.
- Componentes pequenos, chaves estáveis, props/estado imutáveis. Memoização e estado global só com necessidade demonstrável.
- Diagnóstico de erros no cliente comum com status e traceId, sem registrar corpos, dados pessoais ou URLs com query.
- Rodar `npm run build` e `npm run lint` após alterações relevantes; conferir largura de celular e teclado.
- Atualizar o README do frontend com runtime, instalação, proxy e comandos. Não versionar `node_modules`, `dist`, segredos ou artefatos temporários.

## Referências técnicas

- [React: You Might Not Need an Effect](https://react.dev/learn/you-might-not-need-an-effect)
- [Axios: cancelamento](https://axios-http.com/docs/cancellation)
- [Vite: variáveis de ambiente](https://vite.dev/guide/env-and-mode)
- [Tailwind CSS com Vite](https://tailwindcss.com/docs/installation/using-vite)

Mudanças nestas regras devem acompanhar a justificativa e o alcance da decisão; não criar arquitetura paralela ou exceções silenciosas.
