import { NavLink } from 'react-router'
import './Sidebar.css'

const menuItems = [
  { label: 'Dashboard', to: '/dashboard' },
  { label: 'Commits', to: '/commits' },
  { label: 'Timeline', to: '/timeline' },
  { label: 'Releases', to: '/releases' },
  { label: 'Repositorios', to: '/repositorios' },
]

export function Sidebar() {
  return (
    <aside className="sidebar">
      <nav>
        <ul className="sidebar-menu">
          {menuItems.map((item) => (
            <li key={item.to}>
              {/* NavLink troca a rota sem recarregar a pagina
                  e recebe isActive para marcar o item atual */}
              <NavLink
                to={item.to}
                className={({ isActive }) =>
                  isActive ? 'sidebar-item sidebar-item-active' : 'sidebar-item'
                }
              >
                {item.label}
              </NavLink>
            </li>
          ))}
        </ul>
      </nav>
    </aside>
  )
}
