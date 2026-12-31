import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    // The browser only talks to this server, so no CORS setup is needed.
    proxy: { '/api': process.env.API_URL ?? 'http://localhost:5267' },
  },
  test: { environment: 'jsdom', globals: true },
})
