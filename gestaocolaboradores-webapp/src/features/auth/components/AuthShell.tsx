import { Users } from 'lucide-react'
import type { ReactNode } from 'react'

/** Moldura das telas fora da aplicação (login e troca obrigatória de senha). */
export function AuthShell({ title, description, children }: { title: string; description?: string; children: ReactNode }) {
  return (
    <div className="flex min-h-dvh flex-col items-center justify-center bg-canvas px-4 py-10">
      <main className="w-full max-w-sm">
        <p className="mb-6 flex items-center justify-center gap-2 font-semibold">
          <Users aria-hidden="true" className="size-5 text-brand" />
          Gestão de Colaboradores
        </p>
        <section aria-labelledby="auth-title" className="rounded-lg border border-line bg-surface p-6 shadow-xs">
          <h1 id="auth-title" className="text-lg font-semibold">
            {title}
          </h1>
          {description && <p className="mt-1 text-sm text-muted-foreground">{description}</p>}
          <div className="mt-5">{children}</div>
        </section>
      </main>
    </div>
  )
}
