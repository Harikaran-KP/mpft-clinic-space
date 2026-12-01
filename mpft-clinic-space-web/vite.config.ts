/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import tailwindcss from '@tailwindcss/vite'

// https://vite.dev/config/
export default defineConfig({
  devtools: {
    // Remove this `apply` property to enable devtools for build as well
    apply: 'serve',
  },
  plugins: [react(), tailwindcss()],
  server: {
    // Send API calls to the backend, so the browser sees one origin (cookies work, no CORS).
    proxy: {
      '/api': 'http://localhost:5179',
    },
  },
  test: {
    // Run the tests in a simulated browser, with the shared set-up in src/test/setup.ts.
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
  },
})
