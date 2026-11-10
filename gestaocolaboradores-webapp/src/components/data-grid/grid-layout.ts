/** Remove a configuração de colunas salva (usado pelo "Limpar"/"Restaurar"). */
export function clearGridLayout(key: string) {
  try {
    window.localStorage.removeItem(key)
  } catch {
    // Nada a limpar.
  }
}
