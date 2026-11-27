import { driver, type Driver, type DriverHook, type DriveStep } from 'driver.js'
import 'driver.js/dist/driver.css'
import type { Tutorial } from '../auth/types'
import { tours, type TourStep } from './tours'

const POLL_INTERVAL_MS = 150
const WAIT_INTERVAL_MS = 50
/** Tempo máximo esperando o modal abrir ou fechar; depois segue mesmo assim. */
const WAIT_TIMEOUT_MS = 3000

const dialogOpen = () => document.querySelector('[role="dialog"]') !== null

function isVisible(step: TourStep): boolean {
  // Passo dentro de um modal: o alvo ainda não existe; vale se houver onde clicar para abri-lo.
  if (step.openWith) return document.querySelector(step.openWith) !== null
  if (typeof step.element !== 'string') return true
  return (document.querySelector(step.element)?.getClientRects().length ?? 0) > 0
}

/** Tela carregada e sem diálogo ou menu aberto por cima. */
function canStart(ready: string): boolean {
  return document.querySelector(ready) !== null && document.querySelector('main [aria-busy="true"], [role="dialog"], [role="menu"], [role="listbox"]') === null
}

function waitFor(condition: () => boolean, then: () => void) {
  const started = Date.now()
  const timer = window.setInterval(() => {
    if (!condition() && Date.now() - started < WAIT_TIMEOUT_MS) return
    window.clearInterval(timer)
    then()
  }, WAIT_INTERVAL_MS)
}

/** Fecha o modal aberto pelo tutorial como a pessoa faria, com Esc. */
function closeDialog() {
  document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))
}

/**
 * Converte o roteiro em passos do driver.js. Ao entrar num grupo de passos com `openWith`, clica no seletor e espera o
 * alvo; ao sair do grupo (para frente ou para trás), fecha o modal antes de seguir.
 */
function toDriveSteps(steps: TourStep[], state: { opened: boolean }): DriveStep[] {
  const transition = (leave: boolean, enter: TourStep | undefined, move: () => void) => {
    const open = () => {
      if (!enter?.openWith) return move()
      document.querySelector<HTMLElement>(enter.openWith)?.click()
      state.opened = true
      const element = enter.element
      waitFor(() => typeof element !== 'string' || document.querySelector(element) !== null, move)
    }
    if (!leave) return open()
    closeDialog()
    state.opened = false
    waitFor(() => !dialogOpen(), open)
  }

  const hookTo = (leave: boolean, enter: TourStep, move: (active: Driver) => void): DriverHook => (_element, _step, { driver: active }) =>
    transition(leave, enter, () => move(active))

  return steps.map(({ openWith, ...step }, index) => {
    const previous = steps[index - 1]
    const next = steps[index + 1]
    const leave = Boolean(openWith)
    return {
      ...step,
      popover: {
        ...step.popover,
        onNextClick: next && next.openWith !== openWith ? hookTo(leave, next, (active) => active.moveNext()) : undefined,
        onPrevClick: previous && previous.openWith !== openWith ? hookTo(leave, previous, (active) => active.movePrevious()) : undefined,
      },
    }
  })
}

/**
 * Abre o tutorial assim que a tela terminar de carregar, omitindo passos sem alvo visível (papel, empresa única,
 * celular, lista vazia). `onSeen` roda quando a pessoa conclui ou dispensa; não roda no cancelamento, pela função
 * devolvida (troca de tela).
 */
export function startTour(tutorial: Tutorial, onSeen: () => void): () => void {
  const { ready, steps } = tours[tutorial]
  let tour: Driver | undefined
  let cancelled = false
  const state = { opened: false }

  const timer = window.setInterval(() => {
    if (!canStart(ready)) return
    window.clearInterval(timer)
    tour = driver({
      steps: toDriveSteps(steps.filter(isVisible), state),
      animate: !window.matchMedia('(prefers-reduced-motion: reduce)').matches,
      overlayClickBehavior: 'none',
      disableActiveInteraction: true,
      popoverClass: 'app-tour',
      stagePadding: 6,
      stageRadius: 8,
      showProgress: true,
      progressText: '{{current}} de {{total}}',
      nextBtnText: 'Próximo',
      prevBtnText: 'Anterior',
      doneBtnText: 'Concluir',
      closeBtnLabel: 'Fechar tutorial',
      // "Pular tutorial" em todos os passos menos o último: encerra e marca a tela como vista, como o "Concluir".
      onPopoverRender: (popover, { driver: active }) => {
        if (active.isLastStep()) return
        const skip = document.createElement('button')
        skip.type = 'button'
        skip.className = 'app-tour-skip'
        skip.textContent = 'Pular tutorial'
        skip.addEventListener('click', () => active.destroy())
        popover.footer.append(skip)
      },
      onDestroyed: () => {
        // O modal aberto para a explicação não fica para trás.
        if (state.opened && dialogOpen()) closeDialog()
        state.opened = false
        if (!cancelled) onSeen()
      },
    })
    tour.drive()
  }, POLL_INTERVAL_MS)

  return () => {
    cancelled = true
    window.clearInterval(timer)
    if (tour?.isActive()) tour.destroy()
  }
}
