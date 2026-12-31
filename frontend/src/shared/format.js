export const percent = (value) => (value == null ? '–' : `${Math.round(value * 100)}%`)

export const number = (value) =>
  value == null ? 'not available' : typeof value === 'number' ? String(Math.round(value * 100) / 100) : value
