// Runtime settings (config.js, written when the container starts) win over build-time VITE_* values, so one image works in any environment.
declare global { interface Window { __CONFIG__?: Record<string, string> } }

export const setting = (key: string): string => window.__CONFIG__?.[key] || import.meta.env[key] || ''
