import { Link, useParams } from 'react-router-dom'
import { percent } from '../../shared/format.js'
import { Card, Message, RiskBadge, Table } from '../../shared/ui.jsx'
import { useApi } from '../../shared/useApi.js'
import ExplanationPanel from '../explanations/ExplanationPanel.jsx'
import InterventionPanel from '../interventions/InterventionPanel.jsx'

/** One student and one module. Each objective has its own panel, so members rarely edit this file. */
export default function StudentRiskPage() {
  const { id } = useParams()
  const { data, error } = useApi(`predictions/${id}`)
  if (error) return <Message error={error} />
  if (!data) return <Message>Loading…</Message>
  const { summary, history } = data
  const predicted = summary.status === 'Predicted'

  return (
    <>
      <Link to="/predictions" className="text-sm text-brand underline">
        Back to predictions
      </Link>
      <Card
        title={`${summary.studentKey}: ${summary.moduleCode} ${summary.moduleTitle}, semester ${summary.semester}`}
        actions={<RiskBadge level={summary.riskLevel} />}
      >
        {predicted ? (
          <>
            <p className="text-3xl font-semibold">{percent(summary.probability)}</p>
            <p className="text-sm text-muted">
              Estimated chance of failing at the first attempt. This is an estimate, not a certain outcome.
            </p>
          </>
        ) : (
          <Message>No prediction was made. {summary.reasons.join(' ')}</Message>
        )}
      </Card>
      {predicted && (
        <div className="grid items-start gap-5 lg:grid-cols-2">
          <ExplanationPanel predictionId={id} />
          <InterventionPanel predictionId={id} />
        </div>
      )}
      <Card title="Earlier results">
        {history.length === 0 && <Message>None before semester {summary.semester}.</Message>}
        {history.length > 0 && (
          <Table columns={['Semester', 'Module', 'Grade', 'Outcome', 'Attempt']}>
            {history.map((r) => (
              <tr key={`${r.moduleCode}-${r.attempt}`}>
                <td>{r.semester}</td>
                <td>
                  {r.moduleCode} {r.moduleTitle}
                </td>
                <td>{r.grade}</td>
                <td>{r.outcome}</td>
                <td>{r.attempt}</td>
              </tr>
            ))}
          </Table>
        )}
      </Card>
    </>
  )
}
