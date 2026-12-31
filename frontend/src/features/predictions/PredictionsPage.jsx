import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../shared/api.js'
import { useAuth } from '../../shared/auth.js'
import { percent } from '../../shared/format.js'
import { Button, Card, Field, inputStyle, Message, RiskBadge, Table } from '../../shared/ui.jsx'
import { useApi } from '../../shared/useApi.js'

/** Objective 1 */
export default function PredictionsPage() {
  const { user } = useAuth()
  const [params, setParams] = useSearchParams()
  const runs = useApi('prediction-runs')
  const runId = params.get('run') ?? runs.data?.[0]?.id
  const run = runs.data?.find((r) => r.id === runId)
  const predictions = useApi(runId ? `prediction-runs/${runId}/predictions` : null)

  function show(id) {
    setParams({ run: id })
  }

  return (
    <>
      {user.role !== 'Advisor' && (
        <RunForm
          onDone={(created) => {
            runs.reload()
            show(created.id)
          }}
        />
      )}
      <Card
        title={run ? `${run.moduleCode} ${run.moduleTitle}, batch ${run.batchCode}` : 'Results'}
        actions={
          runs.data?.length > 1 && (
            <select aria-label="Earlier runs" value={runId} onChange={(e) => show(e.target.value)} className={`${inputStyle} max-w-sm`}>
              {runs.data.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.moduleCode}, batch {r.batchCode}, run on {new Date(r.createdAt).toLocaleString()}
                </option>
              ))}
            </select>
          )
        }
      >
        {(runs.error ?? predictions.error) && <Message error={runs.error ?? predictions.error} />}
        {(runs.loading || predictions.loading) && <Message>Loading…</Message>}
        {runs.data?.length === 0 && (
          <Message>No predictions yet. An admin imports results on the Data page, then you can predict a module.</Message>
        )}
        {run && predictions.data && (
          <>
            <p className="mb-3 text-sm text-muted">
              {run.high} high, {run.medium} medium, {run.low} low, {run.insufficientEvidence} with insufficient
              evidence. Model {run.modelVersion}.
            </p>
            <Table columns={['Student', 'Risk', 'Estimated chance of failing', '']}>
              {predictions.data.map((p) => (
                <tr key={p.id}>
                  <td>{p.studentKey}</td>
                  <td>
                    <RiskBadge level={p.riskLevel} />
                  </td>
                  <td>{p.probability == null ? p.reasons.join(' ') : percent(p.probability)}</td>
                  <td>
                    <Link to={`/predictions/${p.id}`} className="text-brand underline">
                      Open<span className="sr-only"> {p.studentKey}</span>
                    </Link>
                  </td>
                </tr>
              ))}
            </Table>
          </>
        )}
      </Card>
    </>
  )
}

function RunForm({ onDone }) {
  const batches = useApi('batches')
  const [chosenBatch, setChosenBatch] = useState(null)
  const batch = batches.data?.find((b) => b.id === chosenBatch) ?? batches.data?.[0]
  const modules = useApi(batch ? `batches/${batch.id}/modules` : null)
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)
  // Results exist up to latestSemester, so the next semester is the one worth predicting.
  const next = modules.data?.find((m) => m.semester > batch.latestSemester) ?? modules.data?.[0]

  async function submit(event) {
    event.preventDefault()
    const json = Object.fromEntries(new FormData(event.currentTarget))
    setBusy(true)
    setError(null)
    try {
      onDone(await api('prediction-runs', { method: 'POST', json }))
    } catch (e) {
      setError(e)
    }
    setBusy(false)
  }

  const problem = error ?? batches.error ?? modules.error
  return (
    <Card title="Predict an upcoming module">
      <form onSubmit={submit} className="flex flex-wrap items-end gap-4">
        <Field label="Batch">
          <select
            name="academicBatchId"
            required
            value={batch?.id ?? ''}
            onChange={(e) => setChosenBatch(e.target.value)}
            className={inputStyle}
          >
            {batches.data?.map((b) => (
              <option key={b.id} value={b.id}>
                {b.batchCode} ({b.intakeYear}), results up to semester {b.latestSemester}
              </option>
            ))}
          </select>
        </Field>
        <Field label="Module">
          <select key={batch?.id + next?.code} name="moduleCode" required defaultValue={next?.code} className={inputStyle}>
            {modules.data?.map((m) => (
              <option key={m.code} value={m.code}>
                Semester {m.semester}: {m.code} {m.title}
              </option>
            ))}
          </select>
        </Field>
        <Button type="submit" disabled={busy || !modules.data}>
          {busy ? 'Predicting…' : 'Predict'}
        </Button>
      </form>
      {problem && (
        <div className="mt-4">
          <Message error={problem} />
        </div>
      )}
    </Card>
  )
}
