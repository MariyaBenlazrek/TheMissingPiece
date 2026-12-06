import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Under Aspire (`aspire run`), each API reference injects its address as services__<name>__http__0.
// Without Aspire (`npm run dev` alone) the proxy falls back to each API's fixed launch port.
function api(name: string, fallbackPort: number): string {
  return process.env[`services__${name}__https__0`]
    ?? process.env[`services__${name}__http__0`]
    ?? `http://localhost:${fallbackPort}`
}

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api/users': { target: api('identity-api', 5001), changeOrigin: true },
      '/api/cases': { target: api('case-api', 5002), changeOrigin: true },
      '/api/investigations': { target: api('investigation-api', 5003), changeOrigin: true },
      '/api/evidence': { target: api('evidence-api', 5004), changeOrigin: true },
      '/api/clues': { target: api('evidence-api', 5004), changeOrigin: true },
      '/api/discoveries': { target: api('evidence-api', 5004), changeOrigin: true },
      '/api/interviews': { target: api('interview-api', 5005), changeOrigin: true },
      '/api/progress': { target: api('progress-api', 5006), changeOrigin: true },
    },
  },
})
