import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from './auth.js'
import { Button } from './ui.jsx'
import { useApi } from './useApi.js'

const LINKS = [
  ['/predictions', 'Risk predictions'],
  ['/interventions', 'Support actions'],
  ['/data', 'Data'],
]

export default function Layout() {
  const { user, logout } = useAuth()
  const { data: model } = useApi('model')
  return (
    <>
      <header className="border-b border-line bg-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-6 gap-y-2 px-4 py-3">
          <span className="font-semibold">Academic Risk</span>
          <nav className="flex flex-1 flex-wrap gap-4 text-sm">
            {LINKS.map(([to, label]) => (
              <NavLink
                key={to}
                to={to}
                className={({ isActive }) =>
                  isActive ? 'border-b-2 border-brand pb-0.5 font-medium' : 'text-muted hover:text-ink'
                }
              >
                {label}
              </NavLink>
            ))}
          </nav>
          <span className="text-sm text-muted">
            {user.userName} ({user.role})
          </span>
          <Button secondary onClick={logout}>
            Sign out
          </Button>
        </div>
      </header>
      {model?.isSynthetic && (
        <p className="bg-amber-100 px-4 py-2 text-center text-sm text-amber-950">
          The model was trained on made-up data. These results say nothing about real students.
        </p>
      )}
      <main className="mx-auto max-w-6xl space-y-5 px-4 py-6">
        <Outlet />
      </main>
    </>
  )
}
