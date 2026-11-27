import { useEffect, useRef } from 'react'
import { useLocation } from 'react-router-dom'
import { useAuth } from '../../auth/hooks/useAuth'
import { startTour } from '../startTour'
import { tutorialForPath } from '../tours'

/**
 * Tutorial da tela atual: abre sozinho enquanto o usuário não o tiver visto (registro no servidor) e fecha ao trocar de
 * tela. Devolve a ação para revê-lo, ou `null` quando a tela não tem tutorial.
 */
export function useTutorial(): (() => void) | null {
  const { pathname, search } = useLocation()
  const { state, completeTutorial } = useAuth()
  const tutorial = tutorialForPath(pathname, search)
  const pending = tutorial !== null && state.status === 'authenticated' && !state.user.completedTutorials.includes(tutorial)
  const cancelReplay = useRef<(() => void) | null>(null)

  useEffect(() => {
    if (!tutorial || !pending) return
    return startTour(tutorial, () => void completeTutorial(tutorial))
  }, [tutorial, pending, pathname, completeTutorial])

  useEffect(
    () => () => {
      cancelReplay.current?.()
      cancelReplay.current = null
    },
    [pathname, tutorial],
  )

  if (!tutorial) return null
  return () => {
    // Ainda não visto: já vai abrir (ou está aberto) pelo efeito acima.
    if (pending) return
    cancelReplay.current?.()
    cancelReplay.current = startTour(tutorial, () => undefined)
  }
}
