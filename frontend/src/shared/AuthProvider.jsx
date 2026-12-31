import { useCallback, useEffect, useState } from 'react'
import { api, SIGNED_OUT, storedUser, storeUser } from './api.js'
import { AuthContext } from './auth.js'

export function AuthProvider({ children }) {
  const [user, setUser] = useState(storedUser)

  const login = useCallback(async (userName, password) => {
    const result = await api('auth/login', { method: 'POST', json: { userName, password } })
    storeUser(result)
    setUser(result)
  }, [])

  const logout = useCallback(() => {
    storeUser(null)
    setUser(null)
  }, [])

  useEffect(() => {
    window.addEventListener(SIGNED_OUT, logout)
    return () => window.removeEventListener(SIGNED_OUT, logout)
  }, [logout])

  return <AuthContext value={{ user, login, logout }}>{children}</AuthContext>
}
