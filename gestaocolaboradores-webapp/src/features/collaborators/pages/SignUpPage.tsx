import { CalendarX2, CheckCircle2, Link2Off, Loader2, Lock, RotateCcw } from 'lucide-react'
import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { PublicErrorAlert } from '../../../components/PublicErrorAlert'
import { Button } from '../../../components/ui/button'
import { useRemote } from '../../../hooks/useRemote'
import { AuthShell } from '../../auth/components/AuthShell'
import { SignUpForm } from '../components/SignUpForm'
import { getPublicSignUpLink, signUp, signUpRolesPath } from '../services/collaboratorsService'

/**
 * "Trabalhe Conosco" pelo link da empresa (`/c/:code`, código opaco gerado pela coordenação): autocadastro público na base
 * de colaboradores, sem login e sem acesso ao sistema. Link inexistente mostra aviso; link expirado pede um novo à coordenação.
 */
export function SignUpPage() {
  const { code = '' } = useParams()
  const link = useRemote(`sign-up-link|${code}`, (signal) => getPublicSignUpLink(code, signal))

  if (link.status === 'success') {
    if (link.data.status === 'Expired') {
      return (
        <AuthShell title="Este link expirou" footnote={null}>
          <div className="flex flex-col items-center gap-4 text-center">
            <CalendarX2 aria-hidden="true" className="size-12 text-muted-foreground" />
            <p className="text-sm text-muted-foreground">O prazo deste link de cadastro terminou. Peça um link novo à coordenação de {link.data.tenantName}.</p>
          </div>
        </AuthShell>
      )
    }
    return <SignUp code={code} tenantName={link.data.tenantName} />
  }

  if (link.status === 'error' && link.error.status === 404) return <InvalidSignUpLink />

  return (
    <AuthShell title="Trabalhe conosco" footnote={null}>
      {link.status === 'error' ? (
        <div className="flex flex-col gap-4">
          <PublicErrorAlert error={link.error} />
          <Button type="button" variant="outline" size="lg" className="h-11 gap-2" onClick={link.reload}>
            <RotateCcw aria-hidden="true" className="size-4" /> Tentar novamente
          </Button>
        </div>
      ) : (
        <p role="status" className="flex items-center justify-center gap-2 text-sm text-muted-foreground">
          <Loader2 aria-hidden="true" className="size-4 animate-spin motion-reduce:animate-none" /> Carregando…
        </p>
      )}
    </AuthShell>
  )
}

/** Link inexistente, de empresa inativa ou no formato antigo (pelo nome da empresa), que deixou de valer. */
export function InvalidSignUpLink() {
  return (
    <AuthShell title="Link de cadastro inválido" footnote={null}>
      <div className="flex flex-col items-center gap-4 text-center">
        <Link2Off aria-hidden="true" className="size-12 text-muted-foreground" />
        <p className="text-sm text-muted-foreground">Este link não está mais ativo. Confira o endereço recebido ou peça um link novo à coordenação.</p>
      </div>
    </AuthShell>
  )
}

function SignUp({ code, tenantName }: { code: string; tenantName: string }) {
  const [done, setDone] = useState(false)

  const footnote = (
    <p className="mt-6 flex items-center justify-center gap-2 text-center text-xs text-muted-foreground">
      <Lock aria-hidden="true" className="size-3.5 shrink-0" />
      Seus dados são usados por {tenantName} somente para convocação para os eventos.
    </p>
  )

  if (done) {
    return (
      <AuthShell title="Cadastro enviado" size="md" footnote={footnote}>
        <div role="status" className="flex flex-col items-center gap-4 text-center">
          <CheckCircle2 aria-hidden="true" className="size-12 text-success" />
          <p className="text-sm text-muted-foreground">
            Obrigado! Seu cadastro entrou na base de colaboradores de {tenantName}. Quando houver um evento, a coordenação entra em contato pelo
            telefone informado. Você já pode fechar esta página.
          </p>
        </div>
      </AuthShell>
    )
  }

  return (
    <AuthShell
      title="Trabalhe conosco"
      description={`Cadastre-se para atuar nos eventos de ${tenantName}. A coordenação usa estes dados para montar as equipes e entrar em contato.`}
      size="xl"
      footnote={footnote}
    >
      <SignUpForm
        tenantName={tenantName}
        rolesPath={signUpRolesPath(code)}
        submitLabel="Enviar cadastro"
        onSubmit={async (input) => {
          await signUp(code, input)
          setDone(true)
          window.scrollTo({ top: 0 })
        }}
      />
    </AuthShell>
  )
}
