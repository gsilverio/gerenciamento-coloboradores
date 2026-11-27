import type { DriveStep } from 'driver.js'
import { matchPath } from 'react-router-dom'
import type { Tutorial } from '../auth/types'

/**
 * Passo do tutorial. Passos com `openWith` explicam algo que só existe depois de um clique (um modal): o tutorial clica
 * no seletor ao avançar para o primeiro deles, fecha (Esc) ao sair do grupo e os omite se o seletor não existir.
 */
export interface TourStep extends DriveStep {
  openWith?: string
}

/**
 * Roteiro do tutorial de uma tela. Título e descrição são inseridos como HTML pelo driver.js: usar somente textos fixos
 * deste arquivo, nunca dados da API.
 */
interface Tour {
  /** Elemento que indica que a tela terminou de carregar. */
  ready: string
  steps: TourStep[]
}

const target = (name: string) => `[data-tour="${name}"]`

const step = (name: string, title: string, description: string): TourStep => ({ element: target(name), popover: { title, description } })

const accountStep = step('account', 'Sua conta', 'Aqui você troca a senha, sai do sistema e encontra "Ver tutorial" para rever a explicação da tela em que estiver.')

/** Comum a todas as listagens: a grade se ajusta ao gosto de cada pessoa e fica salva no navegador. */
const gridColumnsStep = step(
  'grid-columns',
  'Deixe a tabela do seu jeito',
  'Em "Colunas" você escolhe quais colunas aparecem. No cabeçalho, arraste a divisa entre os títulos para mudar a largura (dois cliques voltam ao tamanho padrão) e use o menu do título para fixar ou mover a coluna. Tudo fica salvo neste navegador; "Restaurar padrão", em "Colunas", desfaz as mudanças.',
)

/** Primeira sala da lista (linhas clicáveis; a linha de "nenhuma sala" não tem tabindex). */
const firstRoomRow = '[data-tour="grid"] tbody tr[tabindex="0"]'

export const tours: Record<Tutorial, Tour> = {
  Events: {
    ready: target('new-event'),
    steps: [
      { popover: { title: 'Boas-vindas!', description: 'Vamos conhecer o sistema em poucos passos. Cada tela tem sua própria explicação, que aparece só na primeira visita.' } },
      step('nav-events', 'Eventos', 'O ponto de partida: cada evento reúne a equipe, as salas e a presença.'),
      step('nav-collaborators', 'Base de colaboradores', 'Pessoas que se cadastraram pelo Trabalhe Conosco da sua empresa, prontas para serem vinculadas aos eventos.'),
      step('nav-roles', 'Funções', 'O catálogo de funções que você atribui aos colaboradores em qualquer evento.'),
      step('tenant-switcher', 'Empresa atual', 'Você acessa mais de uma empresa: troque por aqui. Cada uma tem seus próprios eventos, base e funções.'),
      accountStep,
      step('new-event', 'Crie um evento', 'Informe nome, data e local. Em seguida você já monta a equipe.'),
      step('grid-toolbar', 'Seus eventos', 'A lista mostra o resumo de cada evento. Clique em uma linha para gerenciá-lo.'),
      gridColumnsStep,
    ],
  },
  EventDetails: {
    ready: target('event-summary'),
    steps: [
      step('event-summary', 'Resumo do evento', 'Presença, alocação e pendências, atualizadas a cada alteração na equipe.'),
      step('registration-link', 'Convide pelo link', 'Gere o link de inscrição, que vale 7 dias, e envie aos colaboradores: quem já tem cadastro informa só o CPF, e quem não tem se cadastra e já entra na lista.'),
      step('staff-add', 'Monte a equipe', 'Adicione pessoas pelo CPF: quem já está na base é encontrado na hora, e quem não está entra nela com o nome informado. Você também pode exportar a lista.'),
      step('staff-filters', 'Encontre quem procura', 'Escolha função, sala, presença e alocação e clique em "Pesquisar". "Limpar" volta a mostrar todos.'),
      step('staff-views', 'Três visualizações', '"Lista" mostra todos em uma tabela; "Salas" mostra as vagas de cada sala e quem já está nelas; "Por função" agrupa a equipe só para consulta; abra cada função para ver quem está nela.'),
      step('grid-toolbar', 'Busca e legenda', 'Busque por nome ou CPF. A legenda explica as cores das linhas.'),
      gridColumnsStep,
      {
        element: '[data-tour="grid"] thead',
        popover: { title: 'Edite na própria lista', description: 'Dê dois cliques em nome, CPF, sala ou observação para editar. Função, presença e alocação mudam com um clique, e tudo é salvo na hora.' },
      },
    ],
  },
  EventRooms: {
    ready: target('new-room'),
    steps: [
      step('rooms-positions', 'Vagas sem sala', 'Funções que o evento precisa fora das salas, como Volante ou Fiscal de banheiro. Cada cartão mostra quantas vagas já estão preenchidas.'),
      step('rooms-configure-positions', 'Configure as vagas', 'Escolha as funções e a quantidade de pessoas em cada uma. As pessoas entram nessas funções pela Lista, sem sala.'),
      step('new-room', 'Cadastre as salas', 'Informe número, participantes, bloco, andar e as vagas por função. Sem vagas informadas, a sala nasce com 1 Chefe de sala e 1 Fiscal de sala.'),
      step('rooms-from-staff', 'Salas digitadas', 'Salas digitadas na Lista que ainda não existem aqui. Cadastre todas de uma vez com um clique.'),
      gridColumnsStep,
      {
        element: '[data-tour="grid"] thead',
        popover: {
          title: 'Acompanhe cada sala',
          description: 'A lista mostra as vagas preenchidas e as pessoas de cada sala. O lápis edita e a lixeira exclui a sala. Clique na linha para abrir os detalhes; vamos abrir uma sala para você ver.',
        },
      },
      {
        ...step('room-details', 'Detalhes da sala', 'Vagas abertas, participantes e localização no topo. Abaixo, cada vaga com quem já ocupa: preencha vagas ou retire pessoas por aqui.'),
        openWith: firstRoomRow,
      },
      {
        ...step('room-history', 'Histórico da sala', 'Tudo o que mudou na sala fica registrado: quem entrou ou saiu, alterações de dados e quando cada uma aconteceu. Abra esta aba para consultar.'),
        openWith: firstRoomRow,
      },
    ],
  },
  Collaborators: {
    ready: target('collaborators-filters'),
    steps: [
      step('sign-up-link', 'Divulgue o cadastro', 'Gere o link do Trabalhe Conosco da sua empresa e envie a quem quiser trabalhar nos eventos. Ele vale 7 dias; depois, renove ou gere outro.'),
      step('import-base', 'Importe uma planilha', 'Inclua nome e CPF de várias pessoas de uma vez. Elas ficam como cadastro pendente até preencherem os próprios dados pelo link.'),
      step('collaborators-filters', 'Filtre a base', 'Escolha função de interesse, cidade, UF, favoritos ou situação do cadastro e clique em "Pesquisar". "Limpar" volta a mostrar todos.'),
      step('grid-toolbar', 'Consulte os dados', 'Busque por nome ou CPF e clique em uma linha para ver o cadastro completo. A estrela marca favoritos: ao se inscreverem pelo link do evento, ocupam automaticamente a primeira vaga aberta entre as funções que escolheram. Para escalar alguém, use "Adicionar colaborador" na tela do evento.'),
      gridColumnsStep,
    ],
  },
  Roles: {
    ready: target('new-role'),
    steps: [
      step('new-role', 'Cadastre funções', 'As funções criadas aqui ficam disponíveis em todos os eventos da empresa.'),
      gridColumnsStep,
      {
        element: '[data-tour="grid"] thead',
        popover: { title: 'Edite na própria lista', description: 'Dê dois cliques no nome ou na descrição para alterar. A lixeira exclui funções que não estejam em uso.' },
      },
    ],
  },
  TenantMembers: {
    ready: target('new-member'),
    steps: [
      step('new-member', 'Inclua usuários', 'Dê acesso à empresa pelo e-mail. Quem ainda não tem conta recebe uma senha inicial e a troca no primeiro acesso.'),
      gridColumnsStep,
      {
        element: '[data-tour="grid"] thead',
        popover: { title: 'Gerencie os acessos', description: 'Pelos ícones de cada linha você altera o acesso ou define uma senha provisória, conforme o seu papel.' },
      },
    ],
  },
  Platform: {
    ready: target('platform-tabs'),
    steps: [
      step('platform-tabs', 'Administração da plataforma', 'Alterne entre as empresas cadastradas e todos os usuários do sistema.'),
      step('new-tenant', 'Nova empresa', 'Crie a empresa já com o primeiro responsável, que poderá incluir os demais usuários.'),
      step('grid-toolbar', 'Busca e ações', 'Localize um registro pela busca e use os ícones da linha para as ações de suporte.'),
      gridColumnsStep,
      accountStep,
    ],
  },
}

/** Tutorial da rota (a aba Salas do evento tem o seu, pelo `?view=rooms`), ou `null` quando a tela não tem um. */
export function tutorialForPath(pathname: string, search = ''): Tutorial | null {
  if (matchPath('/events', pathname)) return 'Events'
  if (matchPath('/events/:eventId', pathname)) {
    const view = new URLSearchParams(search).get('view')
    if (view === 'rooms') return 'EventRooms'
    return view === 'board' ? null : 'EventDetails'
  }
  if (matchPath('/collaborators', pathname)) return 'Collaborators'
  if (matchPath('/roles', pathname)) return 'Roles'
  if (matchPath('/users', pathname)) return 'TenantMembers'
  if (matchPath('/platform/*', pathname)) return 'Platform'
  return null
}
