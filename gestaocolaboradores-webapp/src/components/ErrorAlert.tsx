import { AlertTriangle } from 'lucide-react'
import type { ApiError } from '../types/api-error'
import { Button } from './ui/button'

interface ErrorAlertProps {
  error: ApiError
  onRetry?: () => void
  className?: string
}

/** Mensagem de erro da API com código de rastreio para diagnóstico e opção de tentar novamente. */
export function ErrorAlert({ error, onRetry, className }: ErrorAlertProps) {
  return (
    <div role="alert" className={`flex flex-wrap items-start gap-3 rounded-md border border-danger/30 bg-danger/5 p-3 text-sm text-danger ${className ?? ''}`}>
      <AlertTriangle aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      <div className="min-w-0 flex-1">
        <p className="font-medium">{error.message}</p>
        {error.traceId && <p className="mt-0.5 text-xs text-muted-foreground">Código para suporte: {error.traceId}</p>}
      </div>
      {onRetry && (
        <Button type="button" variant="outline" size="sm" onClick={onRetry}>
          Tentar novamente
        </Button>
      )}
    </div>
  )
}
