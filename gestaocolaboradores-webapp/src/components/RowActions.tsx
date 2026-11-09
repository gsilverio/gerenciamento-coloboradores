import { EllipsisVertical, Pencil, Trash2 } from 'lucide-react'
import { Button } from './ui/button'
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from './ui/dropdown-menu'

interface RowActionsProps {
  label: string
  onEdit: () => void
  onDelete: () => void
  deleteLabel?: string
}

/** Menu de ações da linha (editar/remover). */
export function RowActions({ label, onEdit, onDelete, deleteLabel = 'Remover' }: RowActionsProps) {
  return (
    <div onClick={(e) => e.stopPropagation()}>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button type="button" variant="ghost" mode="icon" size="icon" className="size-9" aria-label={`Ações: ${label}`}>
            <EllipsisVertical />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end" className="w-44">
          <DropdownMenuItem onSelect={onEdit}>
            <Pencil className="size-4" /> Editar
          </DropdownMenuItem>
          <DropdownMenuItem onSelect={onDelete} className="text-danger">
            <Trash2 className="size-4" /> {deleteLabel}
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  )
}
