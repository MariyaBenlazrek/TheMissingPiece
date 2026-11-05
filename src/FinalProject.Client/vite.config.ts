import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// Resolve .env from this config's folder, not the shell's working directory.
const configDir = fileURLToPath(new URL('.', import.meta.url))

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, configDir, '')
  const investigationApi = env.INVESTIGATION_API_URL || 'http://localhost:45447'
  const evidenceApi = env.EVIDENCE_API_URL || 'http://localhost:45449'

  return {
    plugins: [react()],
    server: {
      proxy: {
        '/api/investigations': { target: investigationApi, changeOrigin: true },
        '/api/evidence': { target: evidenceApi, changeOrigin: true },
        '/api/clues': { target: evidenceApi, changeOrigin: true },
        '/api/discoveries': { target: evidenceApi, changeOrigin: true },
      },
    },
  }
})
