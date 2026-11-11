import type { ReactNode } from 'react'
import { AuthContext } from '../hooks/authContext'
import { useAuthSession } from '../hooks/useAuthSession'

/** Disponibiliza a sessão para a árvore. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const session = useAuthSession()
  return <AuthContext.Provider value={session}>{children}</AuthContext.Provider>
}
