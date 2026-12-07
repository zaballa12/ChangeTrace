import { useState } from 'react'
import { NavLink, useLocation } from 'react-router'
import {
  BrainCircuit,
  ChevronRight,
  FolderGit2,
  GitCommitHorizontal,
  History,
  LayoutDashboard,
  MessagesSquare,
  Settings,
  Tag,
  type LucideIcon,
} from 'lucide-react'
import { cn } from '@/lib/utils'

type MenuItem = { label: string; to: string; icon: LucideIcon }

const mainItems: MenuItem[] = [
  { label: 'Dashboard', to: '/dashboard', icon: LayoutDashboard },
  { label: 'Commits', to: '/commits', icon: GitCommitHorizontal },
  { label: 'Timeline', to: '/timeline', icon: History },
  { label: 'Pergunte ao histórico', to: '/pergunte', icon: MessagesSquare },
  { label: 'Releases', to: '/releases', icon: Tag },
]

const settingsItems: MenuItem[] = [
  { label: 'Repositórios', to: '/configuracoes/repositorios', icon: FolderGit2 },
  { label: 'Contexto da IA', to: '/configuracoes/contexto-ia', icon: BrainCircuit },
]

const itemClasses =
  'rounded-md px-3 py-2 text-sm text-muted-foreground transition-colors hover:bg-accent hover:text-accent-foreground'

function MenuLink({ item }: { item: MenuItem }) {
  return (
    <NavLink
      to={item.to}
      // cn junta as classes e resolve conflitos entre elas
      className={({ isActive }) =>
        cn(
          itemClasses,
          'flex items-center gap-2.5',
          isActive && 'bg-accent font-medium text-accent-foreground',
        )
      }
    >
      <item.icon className="size-4 shrink-0" />
      {item.label}
    </NavLink>
  )
}

type MenuGroupProps = {
  label: string
  icon: LucideIcon
  items: MenuItem[]
}

function MenuGroup({ label, icon: Icon, items }: MenuGroupProps) {
  const location = useLocation()

  // comeca aberto se a tela atual for um dos subitens, pra o item ativo ficar visivel
  const [open, setOpen] = useState(() =>
    items.some((item) => location.pathname.startsWith(item.to)),
  )

  return (
    <div className="flex flex-col gap-1">
      <button
        type="button"
        aria-expanded={open}
        onClick={() => setOpen((value) => !value)}
        className={cn(itemClasses, 'flex items-center gap-2.5')}
      >
        <Icon className="size-4 shrink-0" />
        <span className="flex-1 text-left">{label}</span>
        <ChevronRight
          className={cn('size-4 transition-transform duration-200', open && 'rotate-90')}
        />
      </button>

      {open && (
        <div className="ml-3 flex flex-col gap-1 border-l pl-2">
          {items.map((item) => (
            <MenuLink key={item.to} item={item} />
          ))}
        </div>
      )}
    </div>
  )
}

export function Sidebar() {
  return (
    <aside className="w-56 shrink-0 border-r p-3">
      <nav className="flex flex-col gap-1">
        {mainItems.map((item) => (
          <MenuLink key={item.to} item={item} />
        ))}

        <MenuGroup label="Configuração" icon={Settings} items={settingsItems} />
      </nav>
    </aside>
  )
}
