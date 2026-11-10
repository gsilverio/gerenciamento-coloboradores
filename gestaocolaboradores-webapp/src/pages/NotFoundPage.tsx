import { Link } from 'react-router-dom'

/** Rota inexistente. */
export function NotFoundPage() {
  return (
    <section aria-labelledby="not-found-title">
      <h1 id="not-found-title" className="text-xl font-semibold">
        Página não encontrada
      </h1>
      <p className="mt-2 text-sm text-muted-foreground">O endereço acessado não existe.</p>
      <Link to="/" className="mt-4 inline-flex min-h-11 items-center font-medium text-brand underline">
        Voltar ao início
      </Link>
    </section>
  )
}
