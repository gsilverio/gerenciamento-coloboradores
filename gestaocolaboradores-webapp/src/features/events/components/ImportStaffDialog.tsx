import { useState, type FormEvent } from 'react'
import { FileSpreadsheet } from 'lucide-react'
import { ErrorAlert } from '../../../components/ErrorAlert'
import { FormField } from '../../../components/FormField'
import { Button } from '../../../components/ui/button'
import { Dialog, DialogBody, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../../../components/ui/dialog'
import { toApiError } from '../../../services/http'
import type { ApiError } from '../../../types/api-error'
import { importStaff } from '../services/eventsService'
import type { ImportResult } from '../types'

interface ImportStaffDialogProps {
  eventId: string
  open: boolean
  onOpenChange: (open: boolean) => void
  /** Chamado quando ao menos um colaborador foi importado. */
  onImported: () => void
}

/** Importação de planilha (.xlsx ou .csv; coluna A = nome, coluna B = CPF) para pré-cadastro sem função. */
export function ImportStaffDialog({ eventId, open, onOpenChange, onImported }: ImportStaffDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-xl" aria-describedby={undefined}>
        {open && <ImportForm eventId={eventId} onClose={() => onOpenChange(false)} onImported={onImported} />}
      </DialogContent>
    </Dialog>
  )
}

function ImportForm({ eventId, onClose, onImported }: { eventId: string; onClose: () => void; onImported: () => void }) {
  const [file, setFile] = useState<File | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [result, setResult] = useState<ImportResult | null>(null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!file || busy) return
    setBusy(true)
    setError(null)
    setResult(null)
    try {
      const imported = await importStaff(eventId, file)
      setResult(imported)
      if (imported.imported > 0) onImported()
    } catch (reason) {
      setError(toApiError(reason))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      <DialogHeader>
        <DialogTitle>Importar colaboradores</DialogTitle>
      </DialogHeader>
      <DialogBody className="flex flex-col gap-4">
        <div className="rounded-md border border-line bg-canvas p-3 text-sm text-muted-foreground">
          <p>
            Envie uma planilha <strong className="text-ink">.xlsx</strong> ou <strong className="text-ink">.csv</strong> com o <strong className="text-ink">nome</strong> na
            coluna A e o <strong className="text-ink">CPF</strong> na coluna B. A linha de cabeçalho é opcional.
          </p>
          <p className="mt-1">Os colaboradores entram sem função e com presença pendente; CPFs que já estão no evento são ignorados.</p>
        </div>

        {error && <ErrorAlert error={error} />}

        <FormField id="import-file" label="Arquivo" required hint="Até 5 MB e 2.000 linhas.">
          {(control) => (
            <input
              {...control}
              type="file"
              accept=".xlsx,.csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,text/csv"
              disabled={busy}
              onChange={(e) => {
                setFile(e.target.files?.[0] ?? null)
                setResult(null)
                setError(null)
              }}
              className="block w-full cursor-pointer rounded-md border border-line bg-white text-sm file:mr-3 file:cursor-pointer file:border-0 file:border-r file:border-line file:bg-canvas file:px-3 file:py-2 file:text-sm file:font-medium"
            />
          )}
        </FormField>

        {result && <ImportSummary result={result} />}
      </DialogBody>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose} disabled={busy}>
          {result ? 'Fechar' : 'Cancelar'}
        </Button>
        <Button type="submit" variant="primary" disabled={!file || busy}>
          <FileSpreadsheet /> {busy ? 'Importando…' : 'Importar'}
        </Button>
      </DialogFooter>
    </form>
  )
}

function ImportSummary({ result }: { result: ImportResult }) {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-2">
      <p className="rounded-md bg-soft px-3 py-2 text-sm text-brand-strong">
        <strong>{result.imported}</strong> importado(s) · <strong>{result.skipped}</strong> ignorado(s) por CPF repetido · <strong>{result.invalid}</strong> com erro.
        {result.imported > 0 && ' Atribua as funções pela lista (filtro "Sem função") ou pela visualização por função.'}
      </p>
      {result.issues.length > 0 && (
        <div className="max-h-48 overflow-auto rounded-md border border-line" role="region" aria-label="Linhas não importadas" tabIndex={0}>
          <table className="w-full text-left text-xs">
            <thead className="sticky top-0 bg-canvas">
              <tr>
                <th className="px-2 py-1.5 font-medium">Linha</th>
                <th className="px-2 py-1.5 font-medium">Nome</th>
                <th className="px-2 py-1.5 font-medium">Motivo</th>
              </tr>
            </thead>
            <tbody>
              {result.issues.map((issue) => (
                <tr key={`${issue.row}-${issue.reason}`} className="border-t border-line">
                  <td className="px-2 py-1.5 tabular-nums">{issue.row}</td>
                  <td className="px-2 py-1.5">{issue.name ?? '—'}</td>
                  <td className="px-2 py-1.5 text-muted-foreground">{issue.reason}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
