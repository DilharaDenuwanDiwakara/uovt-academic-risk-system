import axios from 'axios'

const STORAGE_KEY = 'academic-risk-user'
export const SIGNED_OUT = 'signed-out'

export function storedUser() {
  const user = JSON.parse(sessionStorage.getItem(STORAGE_KEY) ?? 'null')
  return user && new Date(user.expiresAt) > new Date() ? user : null
}

export function storeUser(user) {
  if (user) sessionStorage.setItem(STORAGE_KEY, JSON.stringify(user))
  else sessionStorage.removeItem(STORAGE_KEY)
}

export class ApiError extends Error {
  constructor(status, body) {
    super(body?.title ?? 'The server could not be reached. Is the API running?')
    this.status = status
    this.body = body
  }
}

/** Calls the .NET API. Throws ApiError with a readable message when something goes wrong. */
export async function api(path, { method = 'GET', json, form } = {}) {
  const user = storedUser()
  try {
    const response = await axios({
      url: `/api/${path}`,
      method,
      data: json ?? form,
      headers: user ? { Authorization: `Bearer ${user.token}` } : {},
    })
    return response.data
  } catch (error) {
    const { status, data } = error.response ?? {}
    if (status === 401 && user) window.dispatchEvent(new Event(SIGNED_OUT))
    if (status === 403) throw new ApiError(403, { title: 'Your role is not allowed to do this.' })
    throw new ApiError(status, data)
  }
}
