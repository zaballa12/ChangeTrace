import { ArrowLeft } from 'lucide-react'
import { Link } from 'react-router'
import { buttonVariants } from '@/components/ui/button'

type BackButtonProps = {
  to: string
  label: string
}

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
