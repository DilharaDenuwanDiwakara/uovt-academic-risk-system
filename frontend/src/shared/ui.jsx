/** Small building blocks used by all three objectives. */

export function Card({ title, children, actions }) {
  return (
    <section className="rounded-lg border border-line bg-white p-5">
      {title && (
        <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
          <h2 className="text-lg font-semibold">{title}</h2>
          {actions}
        </div>
      )}
      {children}
    </section>
  )
}

export function Button({ secondary, className = '', ...props }) {
  const look = secondary
    ? 'border border-line bg-white hover:bg-page'
    : 'bg-brand text-white hover:brightness-110'
  return (
    <button
      type="button"
      className={`cursor-pointer rounded-md px-3 py-1.5 text-sm font-medium disabled:cursor-default disabled:opacity-50 ${look} ${className}`}
      {...props}
    />
  )
}

export function Field({ label, children }) {
  return (
    <label className="block text-sm">
      <span className="mb-1 block text-muted">{label}</span>
      {children}
    </label>
  )
}

export const inputStyle = 'w-full rounded-md border border-line bg-white px-3 py-1.5 text-sm'

export function Message({ error, children }) {
  return (
    <p
      role={error ? 'alert' : undefined}
      className={`text-sm ${error ? 'rounded-md bg-red-50 px-3 py-2 text-red-800' : 'text-muted'}`}
    >
      {error?.message ?? children}
    </p>
  )
}

export function Table({ columns, children }) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-left text-sm">
        <thead className="border-b border-line text-muted">
          <tr>
            {columns.map((c) => (
              <th key={c} className="py-2 pr-4 font-medium">
                {c}
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="divide-y divide-line [&_td]:py-2 [&_td]:pr-4">{children}</tbody>
      </table>
    </div>
  )
}

const RISK_LOOK = {
  High: ['▲', 'bg-red-100 text-red-900'],
  Medium: ['◆', 'bg-amber-100 text-amber-900'],
  Low: ['●', 'bg-emerald-100 text-emerald-900'],
}

export function RiskBadge({ level }) {
  const [icon, look] = RISK_LOOK[level] ?? ['–', 'bg-slate-100 text-slate-700']
  return (
    <span className={`inline-block whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium ${look}`}>
      <span aria-hidden="true">{icon}</span> {level ? `${level} risk` : 'Insufficient evidence'}
    </span>
  )
}
