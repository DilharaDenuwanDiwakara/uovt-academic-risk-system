import { useState } from 'react'
import { api } from '../../shared/api.js'
import { useAuth } from '../../shared/auth.js'
import { Button, Card, Message } from '../../shared/ui.jsx'
import { useApi } from '../../shared/useApi.js'
import InterventionItem from './InterventionItem.jsx'

/** Objective 3: suggestions for one prediction, with the lecturer's decisions. */
export default function InterventionPanel({ predictionId }) {
  const { user } = useAuth()
  const { data, error, reload } = useApi(`interventions?predictionId=${predictionId}`)
  const [failure, setFailure] = useState(null)
  const [noMatch, setNoMatch] = useState(false)

  async function suggest() {
    setFailure(null)
    try {
      const created = await api(`predictions/${predictionId}/recommendations`, { method: 'POST' })
      setNoMatch(created.length === 0)
      reload()
    } catch (e) {
      setFailure(e)
    }
  }

  return (
    <Card title="Support suggestions">
      {(error ?? failure) && <Message error={error ?? failure} />}
      {data?.length === 0 && (
        <div className="space-y-3">
          <Message>
            {noMatch ? 'No approved rule matches this student.' : 'No suggestions have been requested yet.'}
          </Message>
          {user.role !== 'Admin' && !noMatch && <Button onClick={suggest}>Suggest support</Button>}
        </div>
      )}
      <ul className="divide-y divide-line">
        {data?.map((item) => (
          <InterventionItem key={item.id} item={item} onChanged={reload} />
        ))}
      </ul>
    </Card>
  )
}
