import axios, { AxiosInstance } from 'axios'

export interface ApiClientConfig {
  baseURL: string
  token?: string
}

export class ApiClient {
  private client: AxiosInstance

  constructor(config: ApiClientConfig) {
    this.client = axios.create({
      baseURL: config.baseURL,
      headers: {
        'Content-Type': 'application/json',
      },
    })

    if (config.token) {
      this.setAuthToken(config.token)
    }
  }

  setAuthToken(token: string) {
    this.client.defaults.headers.common['Authorization'] = `Bearer ${token}`
  }

  clearAuthToken() {
    delete this.client.defaults.headers.common['Authorization']
  }

  async get<T>(path: string) {
    const response = await this.client.get<T>(path)
    return response.data
  }

  async post<T, D>(path: string, data: D) {
    const response = await this.client.post<T>(path, data)
    return response.data
  }

  async patch<T, D>(path: string, data: D) {
    const response = await this.client.patch<T>(path, data)
    return response.data
  }

  async delete(path: string) {
    await this.client.delete(path)
  }
}

export const investigationClient = new ApiClient({
  baseURL: import.meta.env.VITE_INVESTIGATION_API_URL || 'http://localhost:5000/api',
})

export const evidenceClient = new ApiClient({
  baseURL: import.meta.env.VITE_EVIDENCE_API_URL || 'http://localhost:5001/api',
})
