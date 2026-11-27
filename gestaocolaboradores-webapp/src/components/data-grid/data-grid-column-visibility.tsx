import { type ReactNode } from "react";
import { type Table } from "@tanstack/react-table";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "../ui/dropdown-menu";

function DataGridColumnVisibility<TData>({
  table,
  trigger,
  onReset,
}: {
  table: Table<TData>;
  trigger: ReactNode;
  onReset?: () => void;
}) {
  const hideableColumns = table
    .getAllLeafColumns()
    .filter((column) => column.getCanHide());

  const visibleHideableCount = hideableColumns.filter((column) =>
    column.getIsVisible(),
  ).length;

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>{trigger}</DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="min-w-[150px] bg-[#f3f3f3]">
        <DropdownMenuLabel className="font-medium">
          Alternar Colunas
        </DropdownMenuLabel>
        {table
          .getAllColumns()
          .filter(
            (column) =>
              Boolean(column.columnDef.meta?.headerTitle) && column.getCanHide(),
          )
          .map((column) => {
            return (
              <DropdownMenuCheckboxItem
                key={column.id}
                className=""
                checked={column.getIsVisible()}
                onSelect={(event) => event.preventDefault()}
                onCheckedChange={(value) => column.toggleVisibility(!!value)}
                disabled={column.getIsVisible() && visibleHideableCount === 1}
              >
                {column.columnDef.meta?.headerTitle || column.id}
              </DropdownMenuCheckboxItem>
            );
          })}
        {onReset && (
          <>
            <DropdownMenuSeparator />

            <DropdownMenuItem
              onSelect={(event) => {
                event.preventDefault();
                onReset();
              }}
            >
              Restaurar padrão
            </DropdownMenuItem>
          </>
        )}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

export { DataGridColumnVisibility };
