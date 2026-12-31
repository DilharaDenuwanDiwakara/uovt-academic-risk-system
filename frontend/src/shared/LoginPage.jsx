import { useState } from 'react'
import { useAuth } from './auth.js'
import { Button, Field, inputStyle, Message } from './ui.jsx'

export default function LoginPage() {
  const { login } = useAuth()
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  async function submit(event) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setBusy(true)
    setError(null)
    try {
      await login(form.get('userName'), form.get('password'))
    } catch (e) {
      setError(e)
      setBusy(false)
    }
  }

  return (
    <main className="mx-auto mt-24 max-w-sm px-4">
      <form onSubmit={submit} className="space-y-4 rounded-lg border border-line bg-white p-6">
        <h1 className="text-xl font-semibold">Academic Risk</h1>
        <Field label="User name">
          <input name="userName" autoComplete="username" required className={inputStyle} />
        </Field>
        <Field label="Password">
          <input name="password" type="password" autoComplete="current-password" required className={inputStyle} />
        </Field>
        {error && <Message error={error} />}
        <Button type="submit" disabled={busy} className="w-full">
          Sign in
        </Button>
      </form>
    </main>
  )
}
