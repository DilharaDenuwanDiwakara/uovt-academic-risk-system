import { useState } from 'react'
import { api } from '../../shared/api.js'
import { useAuth } from '../../shared/auth.js'
import { Button, Card, Field, Message, Table } from '../../shared/ui.jsx'
import { useApi } from '../../shared/useApi.js'

export default function DataPage() {
  const { user } = useAuth()
  const summary = useApi('data/summary')
  const [report, setReport] = useState(null)
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  async function upload(event) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    setReport(null)
    try {
      setReport(await api('data/results', { method: 'POST', form: new FormData(event.currentTarget) }))
      summary.reload()
    } catch (e) {
      if (e.status === 422 && e.body?.errors) setReport(e.body)
      else setError(e)
    }
    setBusy(false)
  }

  return (
    <>
      <Card title="Stored results">
        {summary.error && <Message error={summary.error} />}
        {summary.data && (
          <p className="text-sm">
            {summary.data.students} students in {summary.data.batches} batches, {summary.data.results} exam results
          </p>
        )}
      </Card>
      {user.role === 'Admin' && (
        <Card title="Import exam results">
          <form onSubmit={upload} className="space-y-4">
            <Field label="CSV file with pseudonymous student keys only">
              <input
                type="file"
                name="file"
                accept=".csv"
                required
                className="rounded-md border border-line p-1.5 text-sm"
              />
            </Field>
            <Button type="submit" disabled={busy}>
              {busy ? 'Importing…' : 'Import'}
            </Button>
          </form>
          <div className="mt-4 space-y-3">
            {error && <Message error={error} />}
            {report && report.errors.length === 0 && (
              <Message>
                Added {report.rowsAdded} of {report.rowsRead} rows. {report.rowsAlreadyStored} were already stored.
              </Message>
            )}
            {report && report.errors.length > 0 && (
              <>
                <Message error={{ message: `Nothing was imported. ${report.errors.length} problems were found.` }} />
                <Table columns={['Line', 'Problem']}>
                  {report.errors.slice(0, 50).map((e, i) => (
                    <tr key={i}>
                      <td>{e.line}</td>
                      <td>{e.message}</td>
                    </tr>
                  ))}
                </Table>
                {report.errors.length > 50 && <Message>Only the first 50 are shown.</Message>}
              </>
            )}
          </div>
        </Card>
      )}
    </>
  )
}
