import { ArrowLeft } from 'lucide-react'
import { Link } from 'react-router'
import { buttonVariants } from '@/components/ui/button'

type BackButtonProps = {
  /** pra onde volta, ex: "/commits" */
  to: string
  /** nome da tela de destino, usado na dica: "Voltar para Commits" */
  label: string
}

/**
 * Botao de voltar das telas de detalhe e edicao. Fica a esquerda do titulo,
 * no lugar do link de texto "← Lista".
 */
export function BackButton({ to, label }: BackButtonProps) {
  return (
    <Link
      to={to}
      title={`Voltar para ${label}`}
      aria-label={`Voltar para ${label}`}
      className={buttonVariants({ variant: 'outline', size: 'icon-lg' })}
    >
      <ArrowLeft className="size-5" />
    </Link>
  )
}
