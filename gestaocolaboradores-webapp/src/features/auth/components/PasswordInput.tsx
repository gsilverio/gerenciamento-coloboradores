import { Eye, EyeOff } from 'lucide-react'
import { useState, type ComponentProps, type KeyboardEvent } from 'react'
import { Input } from '../../../components/ui/input'

type PasswordInputProps = Omit<ComponentProps<typeof Input>, 'type'> & {
  autoComplete: 'current-password' | 'new-password'
}

/**
 * Campo de senha com botão para mostrar/ocultar e aviso de Caps Lock. Mantém colar e gerenciadores de senha
 * funcionando (autenticação acessível); `autoComplete` informa ao navegador se é a senha atual ou uma nova.
 */
export function PasswordInput({ className, onKeyDown, onKeyUp, onBlur, id, ...props }: PasswordInputProps) {
  const [visible, setVisible] = useState(false)
  const [capsLock, setCapsLock] = useState(false)
  const capsLockId = id ? `${id}-capslock` : undefined

  const trackCapsLock = (event: KeyboardEvent<HTMLInputElement>) => setCapsLock(event.getModifierState('CapsLock'))

  return (
    <div>
      <div className="relative">
        <Input
          {...props}
          id={id}
          type={visible ? 'text' : 'password'}
          size="lg"
          className={`pr-12 ${className ?? ''}`}
          onKeyDown={(event) => {
            trackCapsLock(event)
            onKeyDown?.(event)
          }}
          onKeyUp={(event) => {
            trackCapsLock(event)
            onKeyUp?.(event)
          }}
          onBlur={(event) => {
            setCapsLock(false)
            onBlur?.(event)
          }}
        />
        <button
          type="button"
          onClick={() => setVisible((value) => !value)}
          aria-label={visible ? 'Ocultar senha' : 'Mostrar senha'}
          aria-pressed={visible}
          className="absolute inset-y-0 right-0 inline-flex w-11 items-center justify-center rounded-r-md text-muted-foreground hover:text-ink focus-visible:outline-2 focus-visible:outline-focus"
        >
          {visible ? <EyeOff aria-hidden="true" className="size-4" /> : <Eye aria-hidden="true" className="size-4" />}
        </button>
      </div>
      <p id={capsLockId} aria-live="polite" className="text-xs text-warning empty:hidden">
        {capsLock ? 'Caps Lock está ativado.' : ''}
      </p>
    </div>
  )
}
