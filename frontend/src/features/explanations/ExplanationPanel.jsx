import { Card, Message } from '../../shared/ui.jsx'
import { useApi } from '../../shared/useApi.js'
import ContributionChart from './ContributionChart.jsx'

/** Objective 2: explains one prediction. Add the summary across many students as a new page in this folder. */
export default function ExplanationPanel({ predictionId }) {
  const { data, error, loading } = useApi(`predictions/${predictionId}/explanation`)
  return (
    <Card title="What shaped this estimate">
      {loading && <Message>Loading…</Message>}
      {error && <Message error={error} />}
      {data && (
        <>
          <ContributionChart contributions={data.contributions} />
          <p className="mt-4 text-sm text-muted">
            Bar lengths show how strongly each item moved the model&apos;s score. They are not percentages, and they do
            not show what caused a student&apos;s results.
          </p>
        </>
      )}
    </Card>
  )
}
