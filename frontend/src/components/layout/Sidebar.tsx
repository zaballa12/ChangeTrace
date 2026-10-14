import './Sidebar.css'

// por enquanto so uma lista fixa; vira navegacao de verdade quando tiver rotas
const menuItems = ['Dashboard', 'Commits', 'Timeline', 'Releases', 'Repositorios']

export function Sidebar() {
  return (
    <aside className="sidebar">
      <nav>
        <ul className="sidebar-menu">
          {menuItems.map((item) => (
            <li key={item} className="sidebar-item">
              {item}
            </li>
          ))}
        </ul>
      </nav>
    </aside>
  )
}
