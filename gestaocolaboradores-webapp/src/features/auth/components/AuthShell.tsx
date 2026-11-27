import { ArrowLeft, ShieldCheck, Users } from 'lucide-react'
import type { ReactNode } from 'react'
import { Button } from '../../../components/ui/button'

interface AuthShellProps {
  title: string
  description?: string
  children: ReactNode
  /** Volta à etapa anterior; mostra "Voltar" ao lado do título. */
  onBack?: () => void
  /** Largura do painel: `md` para login/senha, `xl` para formulários longos (Trabalhe Conosco). */
  size?: 'md' | 'xl'
  /** Rodapé abaixo do painel; padrão: aviso de acesso restrito; `null` omite. */
  footnote?: ReactNode
}

/**
 * Moldura das telas fora da aplicação (login, troca obrigatória de senha e Trabalhe Conosco): formulário centralizado
 * num painel sobre fundo com a cor da marca no topo, identificação do sistema acima e aviso abaixo.
 */
export function AuthShell({ title, description, children, onBack, size = 'md', footnote }: AuthShellProps) {
  return (
    <div className="relative isolate flex min-h-dvh flex-col items-center justify-center overflow-hidden bg-canvas px-4 py-10">
      {/* Faixa da marca atrás do painel, com grade sutil; puramente decorativa. */}
      <div aria-hidden="true" className="absolute inset-x-0 top-0 -z-10 h-[46vh] min-h-72 bg-brand-strong">
        <div className="absolute inset-0 bg-[linear-gradient(to_right,rgb(255_255_255/0.06)_1px,transparent_1px),linear-gradient(to_bottom,rgb(255_255_255/0.06)_1px,transparent_1px)] bg-[size:40px_40px]" />
        <div className="absolute inset-x-0 bottom-0 h-24 bg-gradient-to-b from-transparent to-brand-strong" />
      </div>

      <main className={`w-full ${size === 'xl' ? 'max-w-3xl' : 'max-w-md'}`}>
        <p className="mb-6 flex flex-col items-center gap-3 text-center text-white">
          <span className="inline-flex size-12 items-center justify-center rounded-xl bg-white/10 ring-1 ring-white/20">
            <Users aria-hidden="true" className="size-6" />
          </span>
          <span className="text-lg font-semibold">Gestão de Colaboradores</span>
        </p>

        <section aria-labelledby="auth-title" className="rounded-xl border border-line bg-surface px-6 py-8 shadow-xl shadow-ink/10 sm:px-10">
          <div className="text-center">
            <div className={onBack ? 'grid grid-cols-[auto_1fr_auto] items-center gap-2 sm:grid-cols-[6.5rem_1fr_6.5rem]' : undefined}>
              {onBack && (
                <Button type="button" variant="outline" className="h-11 min-w-11 justify-self-start" aria-label="Voltar" onClick={onBack}>
                  <ArrowLeft /> <span className="hidden sm:inline">Voltar</span>
                </Button>
              )}
              <h1 id="auth-title" className="text-2xl font-semibold tracking-tight">
                {title}
              </h1>
            </div>
            {description && <p className="mt-2 text-sm text-muted-foreground">{description}</p>}
          </div>
          <div className="mt-8">{children}</div>
        </section>

        {footnote !== undefined ? footnote : (
          <p className="mt-6 flex items-center justify-center gap-2 text-xs text-muted-foreground">
            <ShieldCheck aria-hidden="true" className="size-3.5" />
            Acesso restrito a pessoas cadastradas.
          </p>
        )}
      </main>
    </div>
  )
}
