import { useCallback, useEffect, useRef, useState } from 'react'
import { findAddress, type PostalAddress } from '../services/viaCepService'

type LookupStatus = 'idle' | 'loading' | 'found' | 'not-found' | 'error'

/** Consulta de endereço por CEP: cancela a anterior a cada nova busca e ao desmontar. */
export function useAddressLookup() {
  const [status, setStatus] = useState<LookupStatus>('idle')
  const controllerRef = useRef<AbortController | null>(null)

  useEffect(() => () => controllerRef.current?.abort(), [])

  /** Busca o CEP completo; devolve o endereço ou `null` (não encontrado, falha ou cancelado). CEP incompleto só cancela. */
  const lookup = useCallback(async (postalCode: string): Promise<PostalAddress | null> => {
    controllerRef.current?.abort()
    if (postalCode.length !== 8) {
      setStatus('idle')
      return null
    }
    const controller = new AbortController()
    controllerRef.current = controller
    setStatus('loading')
    try {
      const address = await findAddress(postalCode, controller.signal)
      if (controller.signal.aborted) return null
      setStatus(address ? 'found' : 'not-found')
      return address
    } catch {
      if (!controller.signal.aborted) setStatus('error')
      return null
    }
  }, [])

  return { status, lookup }
}
