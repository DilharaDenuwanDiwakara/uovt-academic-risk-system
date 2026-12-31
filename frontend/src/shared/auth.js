import { createContext, useContext } from 'react'

export const AuthContext = createContext(null)

/** Returns { user, login, logout }. The user has userName and role. */
export const useAuth = () => useContext(AuthContext)
