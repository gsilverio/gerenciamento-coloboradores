# Contexto do Gestão de Colaboradores

Leia este contexto antes de consultar os catálogos da skill. As recomendações de busca auxiliam as decisões; os contratos existentes, as regras de arquitetura e a solicitação atual continuam determinando a implementação.

## Fontes e stack

- Arquitetura: `.codex/arquitetura-frontend.mdc`, espelhada em `.claude/rules/arquitetura-frontend.md`. Leia integralmente antes de planejar ou implementar frontend. Para mudanças de contrato, leia também a arquitetura do backend.
- Aplicação: `gestaocolaboradores-webapp/` com React 19, TypeScript estrito, Vite e Tailwind 4. Consultas de stack usam `react` e, quando necessário, `html-tailwind`; exemplos Next.js/shadcn da skill não são a stack deste projeto.
- Estado visual: o CSS global com `@theme` e `src/components/` do webapp. Componentes Metronic (DataGrid, Button, Dialog, Select, DropdownMenu, Input) estão em `src/components/data-grid` e `src/components/ui`; reutilize-os e não instale outro kit.
- Domínio atual: catálogo global de funções e eventos (ex.: aplicação do ENEM) com colaboradores alocados por função, sala (texto livre, com sugestões das salas cadastradas no evento e aviso quando não cadastrada), presença e observação. A tela principal é a gestão do evento: listagem densa, filtros e marcação rápida de presença. Enquanto não houver identidade visual definida, a primeira decisão de paleta/tipografia deve ser proposta e aprovada, não aplicada a partir de uma sugestão automática.

## Direção de interface

- Aplicação administrativa de gestão de pessoas: visual sóbrio e compacto, desktop prioritário, com todas as tarefas também utilizáveis no celular.
- Menos cartões, formulários claros e consistência entre listas, detalhes e navegação. Prefira linhas, divisórias e seções a um cartão por atributo; cards continuam possíveis quando agrupam conteúdo com função real.
- Compacto significa reduzir espaço desperdiçado, não reduzir legibilidade, alvo de toque ou foco. Controles com pelo menos 44 px; leitura confortável com teclado e zoom.
- Não reproduzir o tema ou a arquitetura visual do EasyDFe, SmartContracts ou da horta.

## Critérios para decidir a interface

- Antes de mudar uma tela, identifique tarefa principal, entrada, saída e estados de carregamento, vazio, erro, gravação e conflito. Preserve os percursos já existentes.
- Use cabeçalhos claros, uma ação principal por tela e agrupamento por tarefa.
- Listagens usam paginação, busca e filtros reais da API. Não aplique ordenação/busca apenas sobre a página atual como se abrangesse todos os colaboradores.
- Formulários agrupam campos por assunto (dados pessoais, contrato, lotação, contato), exibem erros junto ao campo e ações previsíveis. Mantenha proteção de rascunho e versão esperada em edições.
- Dados pessoais (CPF, salário, endereço, contato) só aparecem onde a tarefa exige; mascarar por padrão em listagens quando não forem necessários para a decisão.
- Layout desktop prioritário com adaptação para 320/390/768 px; confira desktop em 1280/1920 px quando relevante. Tabelas podem ter rolagem interna identificada; a página não deve transbordar.
- Cores em tokens semânticos no `@theme` (identidade/ação, fundo, texto, secundário, divisória, ênfase, risco, foco). Verifique contraste no uso concreto. Não impor paletas, fontes remotas ou modo escuro sugeridos automaticamente.
- Ícones: Lucide. Mantenha semântica, espessura e tamanhos coerentes; sem emoji como ícone.
- Animações devem ajudar a compreensão e respeitar movimento reduzido. Prefira CSS/Tailwind; uma busca que retorna GSAP não autoriza instalar GSAP.

## Limites do escopo

- Autenticação existe (decisão de 11/11/2026): tela de login, troca obrigatória da senha inicial e menu da conta com "Trocar senha" e "Sair" (`src/features/auth/`). Multi-tenant (17/11/2026): escolha e troca de empresa (`/select-tenant` e seletor no cabeçalho), usuários da empresa em `/users` (Responsável e Administrador: incluir, alterar papel/acesso, senha provisória) e empresas da plataforma em `/platform/tenants`; telas de gestão ficam no menu da conta. Sem cadastro público de usuários nem recuperação de senha por e-mail. O "Trabalhe Conosco" (`/c/:code`, link da empresa gerado na base, válido por 7 dias, decisão de 26/11/2026) e a inscrição em evento (`/i/:code`, link por evento com validade, 25/11/2026) são os formulários públicos. O primeiro é o autocadastro na base de colaboradores da empresa do link (`src/features/collaborators/`), sem criar acesso e sem atalho na tela de login; a coordenação consulta a base em "Base" e inclui pessoas no evento pelo CPF ("Adicionar colaborador").
- Não calcular no browser valores que pertencem ao servidor (folha, saldos, indicadores). A interface apresenta o que a API retorna.
- Não executar escrita no banco, aplicar migrations ou seed apenas para obter uma captura.

## Como usar a busca neste projeto

Exemplos a partir da raiz do repositório:

```powershell
py -3 .claude/skills/ui-ux-pro-max/scripts/search.py "admin compact navigation" --domain ux
py -3 .claude/skills/ui-ux-pro-max/scripts/search.py "form error validation" --stack react
py -3 .claude/skills/ui-ux-pro-max/scripts/search.py "responsive table layout" --stack html-tailwind
```

Para uma direção visual ampla, use `--design-system` como proposta e confronte o resultado com as decisões acima. Não gere landing page de marketing para um fluxo administrativo. Não use `--persist` por padrão; decisões aprovadas pertencem à documentação em `docs/frontend/`. Se a persistência for solicitada, use destino explícito.

Leia `quick-reference.md` somente nos tópicos relevantes. `pro-rules.md` contém recomendações de aplicativos nativos: aplique apenas as compatíveis com web.

## Verificação

Para mudanças de UI, execute `npm run build` e `npm run lint` e confira interação, responsividade, teclado e estados afetados. Em tarefas apenas de documentação/configuração da skill, verifique referências e o funcionamento da busca.
