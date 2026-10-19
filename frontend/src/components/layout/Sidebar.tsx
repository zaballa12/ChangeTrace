import { NavLink } from 'react-router'
import { cn } from '@/lib/utils'

const menuItems = [
  { label: 'Dashboard', to: '/dashboard' },
  { label: 'Commits', to: '/commits' },
  { label: 'Timeline', to: '/timeline' },
  { label: 'Releases', to: '/releases' },
  { label: 'Repositorios', to: '/repositorios' },
]

export function Sidebar() {
  return (
    <aside className="w-56 shrink-0 border-r p-3">
      <nav className="flex flex-col gap-1">
        {menuItems.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            // cn junta as classes e resolve conflitos entre elas
            className={({ isActive }) =>
              cn(
                'rounded-md px-3 py-2 text-sm text-muted-foreground transition-colors',
                'hover:bg-accent hover:text-accent-foreground',
                isActive && 'bg-accent font-medium text-accent-foreground',
              )
            }
          >
            {item.label}
          </NavLink>
        ))}
      </nav>
    </aside>
  )
}
