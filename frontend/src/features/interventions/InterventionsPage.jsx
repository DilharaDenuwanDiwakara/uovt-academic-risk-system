import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Card, inputStyle, Message, RiskBadge, Table } from '../../shared/ui.jsx'
import { useApi } from '../../shared/useApi.js'

const STATUSES = { Suggested: 'Suggested', Accepted: 'Accepted', InProgress: 'In progress', Completed: 'Completed', Dismissed: 'Dismissed' }

/** Objective 3: every support action in one list. */
export default function InterventionsPage() {
  const [status, setStatus] = useState('')
  const { data, error } = useApi(`interventions${status && `?status=${status}`}`)
  return (
    <Card
      title="Support actions"
      actions={
        <select aria-label="Status" value={status} onChange={(e) => setStatus(e.target.value)} className={`${inputStyle} max-w-44`}>
          <option value="">All statuses</option>
          {Object.entries(STATUSES).map(([value, label]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </select>
      }
    >
      {error && <Message error={error} />}
      {data?.length === 0 && <Message>Nothing here yet. Open a student from Risk predictions to request suggestions.</Message>}
      {data?.length > 0 && (
        <Table columns={['Student', 'Module', 'Risk', 'Action', 'Status']}>
          {data.map((i) => (
            <tr key={i.id}>
              <td>
                <Link to={`/predictions/${i.predictionId}`} className="text-brand underline">
                  {i.studentKey}
                </Link>
              </td>
              <td className="whitespace-nowrap">
                {i.moduleCode}, semester {i.semester}
              </td>
              <td>
                <RiskBadge level={i.riskLevel} />
              </td>
              <td>{i.revisedAction ?? i.action}</td>
              <td>{STATUSES[i.status]}</td>
            </tr>
          ))}
        </Table>
      )}
    </Card>
  )
}
