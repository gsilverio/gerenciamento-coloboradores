import { useState, type FormEvent, type ReactNode } from 'react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { Input } from '../../../components/ui/input'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { PasswordInput } from '../../auth/components/PasswordInput'
import { createPlatformTenant } from '../services/platformService'

const minimumPasswordLength = 12
const slugPattern = /^[a-z0-9]+(-[a-z0-9]+)*$/

/** Sugestão de identificador a partir do nome: sem acentos, minúsculas e hífens (3 a 40 caracteres). */
function slugify(name: string): string {
  return name
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 40)
    .replace(/-+$/g, '')
}

interface CreateTenantDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  onSaved: () => void
}

/**
 * Criação de empresa pela plataforma: nome, identificador público (link do Trabalhe Conosco) e o primeiro
 * responsável. A empresa já nasce com o catálogo inicial de funções.
 */
export function CreateTenantDialog({ open, onOpenChange, onSaved }: CreateTenantDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent >{open && <CreateTenantForm onClose={() => onOpenChange(false)} onSaved={onSaved} />}</DialogContent>
    </Dialog>
  )
}

function CreateTenantForm({ onClose, onSaved }: { onClose: () => void; onSaved: () => void }) {
  const [name, setName] = useState('')
  // Enquanto o identificador não for editado, acompanha o nome.
  const [customSlug, setCustomSlug] = useState<string | null>(null)
  const [ownerEmail, setOwnerEmail] = useState('')
  const [ownerName, setOwnerName] = useState('')
  const [password, setPassword] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const slug = customSlug ?? slugify(name)

  const errors = {
    name: name.trim() === '' ? 'Informe o nome da empresa.' : null,
    slug: slug.length >= 3 && slug.length <= 40 && slugPattern.test(slug) ? null : 'Use de 3 a 40 letras minúsculas, números e hífens.',
    ownerEmail: /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(ownerEmail.trim()) ? null : 'Informe um e-mail válido.',
    ownerName: ownerName.trim() === '' ? 'Informe o nome do responsável.' : null,
    password: password.length < minimumPasswordLength ? `Use pelo menos ${minimumPasswordLength} caracteres.` : null,
  }
  const shown = (field: keyof typeof errors) => (touched ? errors[field] : null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setTouched(true)
    if (Object.values(errors).some((value) => value !== null) || busy) return
    setBusy(true)
    setError(null)
    try {
      await createPlatformTenant({
        name: name.trim(),
        slug,
        owner: { email: ownerEmail.trim(), displayName: ownerName.trim(), initialPassword: password },
      })
      onSaved()
      onClose()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={(event) => void submit(event)} noValidate>
      <DialogHeader>
        <DialogTitle>Nova empresa</DialogTitle>
        <DialogDescription>A empresa já nasce com o catálogo inicial de funções e com o primeiro responsável.</DialogDescription>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-6">
        {error && <ErrorAlert error={error} />}
        <Group title="Empresa">
          <FormField id="tenant-name" label="Nome" required error={shown('name')}>
            {(control) => <Input {...control} value={name} maxLength={120} autoFocus onChange={(e) => setName(e.target.value)} />}
          </FormField>
          <FormField
            id="tenant-slug"
            label="Identificador público"
            required
            error={shown('slug')}
            hint="Identificador interno da empresa, em minúsculas, números e hífen. Não muda depois; os links públicos usam um código gerado na base."
          >
            {(control) => (
              <Input {...control} value={slug} maxLength={40} autoComplete="off" spellCheck={false} onChange={(e) => setCustomSlug(e.target.value.toLowerCase())} />
            )}
          </FormField>
        </Group>
        <Group title="Primeiro responsável">
          <FormField id="tenant-owner-email" label="E-mail" required error={shown('ownerEmail')}>
            {(control) => <Input {...control} type="email" value={ownerEmail} maxLength={256} autoComplete="off" onChange={(e) => setOwnerEmail(e.target.value)} />}
          </FormField>
          <FormField id="tenant-owner-name" label="Nome" required error={shown('ownerName')}>
            {(control) => <Input {...control} value={ownerName} maxLength={120} autoComplete="off" onChange={(e) => setOwnerName(e.target.value)} />}
          </FormField>
          <FormField
            id="tenant-owner-password"
            label="Senha inicial"
            required
            error={shown('password')}
            hint="Trocada no primeiro acesso. Se o e-mail já acessa outra empresa, a pessoa continua com a senha que já usa."
          >
            {(control) => <PasswordInput {...control} value={password} maxLength={128} autoComplete="new-password" onChange={(e) => setPassword(e.target.value)} />}
          </FormField>
        </Group>
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          Cancelar
        </Button>
        <Button type="submit" variant="primary" disabled={busy} aria-busy={busy}>
          {busy ? 'Criando…' : 'Criar empresa'}
        </Button>
      </DialogFooter>
    </form>
  )
}

function Group({ title, children }: { title: string; children: ReactNode }) {
  return (
    <fieldset className="flex flex-col gap-4">
      <legend className="mb-3 w-full border-b border-line pb-1.5 text-xs font-semibold uppercase tracking-wide text-brand-strong">{title}</legend>
      {children}
    </fieldset>
  )
}
