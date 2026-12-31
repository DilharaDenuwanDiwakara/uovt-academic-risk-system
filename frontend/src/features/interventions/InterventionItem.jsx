import { useState } from 'react'
import { api } from '../../shared/api.js'
import { useAuth } from '../../shared/auth.js'
import { Button, Field, inputStyle, Message } from '../../shared/ui.jsx'

// Same moves as AllowedMoves in backend/src/AcademicRisk.Domain/Interventions.cs. The API checks them again.
const MOVES = {
  Suggested: [['Accepted', 'Accept'], ['Dismissed', 'Dismiss']],
  Accepted: [['InProgress', 'Start'], ['Dismissed', 'Dismiss']],
  InProgress: [['Completed', 'Complete'], ['Dismissed', 'Dismiss']],
  Completed: [],
  Dismissed: [],
}

export default function InterventionItem({ item, onChanged }) {
  const { user } = useAuth()
  const [action, setAction] = useState(item.revisedAction ?? item.action)
  const [note, setNote] = useState('')
  const [error, setError] = useState(null)
  const moves = user.role === 'Admin' ? [] : MOVES[item.status]

  async function update(status) {
    setError(null)
    const current = item.revisedAction ?? item.action
    try {
      await api(`interventions/${item.id}`, {
        method: 'PATCH',
        json: { status, note, revisedAction: action.trim() === current ? null : action },
      })
      setNote('')
      onChanged()
    } catch (e) {
      setError(e)
    }
  }

  return (
    <li className="space-y-2 py-4 first:pt-0 last:pb-0">
      <div className="flex items-start justify-between gap-3">
        <p className="font-medium">{item.revisedAction ?? item.action}</p>
        <span className="whitespace-nowrap rounded-full bg-slate-100 px-2.5 py-0.5 text-xs">
          {item.status === 'InProgress' ? 'In progress' : item.status}
        </span>
      </div>
      {item.revisedAction && <p className="text-sm text-muted">Originally: {item.action}</p>}
      <p className="text-sm text-muted">Why: {item.rationale}</p>
      {item.note && (
        <p className="text-sm">
          Note: {item.note} <span className="text-muted">({item.updatedBy})</span>
        </p>
      )}
      {moves.length > 0 && (
        <details className="text-sm">
          <summary className="cursor-pointer text-brand">Review</summary>
          <div className="mt-2 space-y-3">
            <Field label="Action (edit to revise it)">
              <textarea rows={2} value={action} onChange={(e) => setAction(e.target.value)} className={inputStyle} />
            </Field>
            <Field label="Note">
              <input value={note} onChange={(e) => setNote(e.target.value)} className={inputStyle} />
            </Field>
            <div className="flex gap-2">
              {moves.map(([status, label], i) => (
                <Button key={status} secondary={i > 0} onClick={() => update(status)}>
                  {label}
                </Button>
              ))}
            </div>
          </div>
        </details>
      )}
      {error && <Message error={error} />}
    </li>
  )
}
