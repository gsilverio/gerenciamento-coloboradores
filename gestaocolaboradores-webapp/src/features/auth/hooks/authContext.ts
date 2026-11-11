import { createContext } from 'react'
import type { AuthContextValue } from '../types'

/** Contexto da sessão; fornecido por `AuthProvider`. */
export const AuthContext = createContext<AuthContextValue | null>(null)
