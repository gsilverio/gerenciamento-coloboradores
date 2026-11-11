import { useContext } from 'react'
import type { AuthContextValue } from '../types'
import { AuthContext } from './authContext'

/** Sessão atual e ações de autenticação. Exige `AuthProvider` acima na árvore. */
export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext)
  if (!value) throw new Error('useAuth precisa estar dentro de AuthProvider.')
  return value
}
