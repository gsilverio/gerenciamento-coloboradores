/** Legenda das cores das linhas (a cor nunca é o único sinal: presença e observação também aparecem nas colunas). */
export function StaffLegend() {
  return (
    <p className="flex flex-wrap items-center justify-end gap-3 text-xs text-muted-foreground">
      <span className="inline-flex items-center gap-1.5">
        <span aria-hidden="true" className="size-3 rounded-sm border border-danger/30 bg-danger-soft" /> Faltou
      </span>
      <span className="inline-flex items-center gap-1.5">
        <span aria-hidden="true" className="size-3 rounded-sm border border-warning/30 bg-warning-soft" /> Com observação
      </span>
    </p>
  )
}
