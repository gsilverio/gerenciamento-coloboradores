import { useCallback, useEffect, useMemo, useState } from 'react'
import { onSessionExpired } from '../../../services/session'
import * as authService from '../services/authService'
import type { AuthContextValue, AuthState } from '../types'

const anonymous: AuthState = { status: 'anonymous', user: null }

/**
 * Estado da sessão: ao abrir, tenta recuperar a sessão pelo cookie de refresh; depois acompanha
 * expirações detectadas pelo cliente HTTP (renovação recusada) e expõe entrar, sair, trocar senha e trocar de empresa.
 */
export function useAuthSession(): AuthContextValue {
  const [state, setState] = useState<AuthState>({ status: 'loading', user: null })

  useEffect(() => {
    let active = true
    const restore = async () => {
      try {
        const user = (await authService.restoreSession()) ? await authService.getCurrentUser() : null
        if (active) setState(user ? { status: 'authenticated', user } : anonymous)
      } catch {
        if (active) setState(anonymous)
      }
    }
    void restore()
    const unsubscribe = onSessionExpired(() => setState(anonymous))
    return () => {
      active = false
      unsubscribe()
    }
  }, [])

  const signIn = useCallback(async (email: string, password: string) => {
    await authService.login(email, password)
    setState({ status: 'authenticated', user: await authService.getCurrentUser() })
  }, [])

  const signOut = useCallback(async () => {
    try {
      await authService.logout()
    } finally {
      setState(anonymous)
    }
  }, [])

  const changePassword = useCallback(async (currentPassword: string, newPassword: string) => {
    await authService.changePassword(currentPassword, newPassword)
    setState({ status: 'authenticated', user: await authService.getCurrentUser() })
  }, [])

  const switchTenant = useCallback(async (tenantId: string) => {
    await authService.switchTenant(tenantId)
    setState({ status: 'authenticated', user: await authService.getCurrentUser() })
  }, [])

  return useMemo(
    () => ({ state, signIn, signOut, changePassword, switchTenant }),
    [state, signIn, signOut, changePassword, switchTenant],
  )
}
