import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Dev server forwards each API prefix to that service's launch port.
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api/users': { target: 'http://localhost:5001', changeOrigin: true },
      '/api/cases': { target: 'http://localhost:5002', changeOrigin: true },
      '/api/investigations': { target: 'http://localhost:5003', changeOrigin: true },
      '/api/evidence': { target: 'http://localhost:5004', changeOrigin: true },
      '/api/clues': { target: 'http://localhost:5004', changeOrigin: true },
      '/api/discoveries': { target: 'http://localhost:5004', changeOrigin: true },
      '/api/interviews': { target: 'http://localhost:5005', changeOrigin: true },
      '/api/progress': { target: 'http://localhost:5006', changeOrigin: true },
    },
  },
})
