import { useState } from 'react'
import { CalendarIcon, X } from 'lucide-react'
import { ptBR } from 'react-day-picker/locale'
import { Calendar } from '@/components/ui/calendar'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { cn } from '@/lib/utils'

type DatePickerProps = {
  id?: string
  // dia no formato yyyy-mm-dd, vazio = sem data (mesmo contrato do input type="date")
  value: string
  onChange: (value: string) => void
  placeholder?: string
  required?: boolean
  className?: string
}

export function DatePicker({
  id,
  value,
  onChange,
  placeholder = 'Selecione',
  required,
  className,
}: DatePickerProps) {
  const [open, setOpen] = useState(false)
  const selected = parseDay(value)

  function select(day: Date | undefined) {
    onChange(day ? formatDay(day) : '')
    setOpen(false)
  }

  return (
    <div className={cn('relative', className)}>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger
          id={id}
          className="flex h-8 w-full items-center gap-2 rounded-lg border border-input bg-transparent pr-8 pl-2.5 text-left text-sm transition-colors outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 dark:bg-input/30 dark:hover:bg-input/50"
        >
          <CalendarIcon className="size-4 shrink-0 text-muted-foreground" />
          <span className={cn('truncate', !selected && 'text-muted-foreground')}>
            {selected ? selected.toLocaleDateString('pt-BR') : placeholder}
          </span>
        </PopoverTrigger>
        <PopoverContent align="start" className="w-auto p-0">
          <Calendar
            className="p-3 [--cell-size:--spacing(8)]"
            mode="single"
            locale={ptBR}
            selected={selected}
            defaultMonth={selected}
            onSelect={select}
            required={required}
          />
        </PopoverContent>
      </Popover>

      {selected && !required && (
        <button
          type="button"
          aria-label="Limpar data"
          onClick={() => onChange('')}
          className="absolute top-1/2 right-1.5 flex size-5 -translate-y-1/2 items-center justify-center rounded text-muted-foreground hover:text-foreground"
        >
          <X className="size-3.5" />
        </button>
      )}
    </div>
  )
}

function parseDay(value: string) {
  if (!value) return undefined
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day)
}

function formatDay(date: Date) {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}
