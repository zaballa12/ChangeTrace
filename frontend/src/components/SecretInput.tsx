import { useState } from 'react'
import { Copy, Eye, EyeOff } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'

type SecretInputProps = {
  id: string
  value: string
  onChange: (value: string) => void
  disabled?: boolean
  required?: boolean
  placeholder?: string
}

/** Campo de segredo: aparece com pontinhos, com botoes de visualizar e copiar. */
export function SecretInput({
  id,
  value,
  onChange,
  disabled,
  required,
  placeholder,
}: SecretInputProps) {
  const [visible, setVisible] = useState(false)

  async function copy() {
    try {
      await navigator.clipboard.writeText(value)
      toast.success('Copiado.')
    } catch {
      toast.error('Não foi possível copiar.')
    }
  }

  return (
    <div className="relative">
      <Input
        id={id}
        type={visible ? 'text' : 'password'}
        value={value}
        disabled={disabled}
        required={required}
        placeholder={placeholder}
        autoComplete="off"
        // espaco a direita pros dois botoes
        className="pr-16"
        onChange={(e) => onChange(e.target.value)}
      />

      <div className="absolute inset-y-0 right-1 flex items-center">
        <Button
          type="button"
          variant="ghost"
          size="icon-xs"
          disabled={disabled || !value}
          title={visible ? 'Esconder' : 'Visualizar'}
          aria-label={visible ? 'Esconder' : 'Visualizar'}
          onClick={() => setVisible((v) => !v)}
        >
          {visible ? <EyeOff /> : <Eye />}
        </Button>

        <Button
          type="button"
          variant="ghost"
          size="icon-xs"
          disabled={disabled || !value}
          title="Copiar"
          aria-label="Copiar"
          onClick={() => void copy()}
        >
          <Copy />
        </Button>
      </div>
    </div>
  )
}
