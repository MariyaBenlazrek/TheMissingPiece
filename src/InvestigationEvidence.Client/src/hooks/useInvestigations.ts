import { useState, useCallback } from 'react'
import { Investigation, CreateInvestigationRequest, UpdateInvestigationRequest, SubmitAccusationRequest } from '../types/contracts'
import { investigationClient } from '../services/apiClient'
import { useLoading } from '../context/LoadingContext'

export const useInvestigations = () => {
  const [investigations, setInvestigations] = useState<Investigation[]>([])
  const [currentInvestigation, setCurrentInvestigation] = useState<Investigation | null>(null)
  const { setIsLoading, setError } = useLoading()

  const getInvestigation = useCallback(async (investigationId: string) => {
    setIsLoading(true)
    setError(null)
    try {
      const data = await investigationClient.get<Investigation>(`/investigations/${investigationId}`)
      setCurrentInvestigation(data)
      return data
    } catch (err: any) {
      const message = err.response?.data?.detail || 'Failed to fetch investigation'
      setError(message)
      throw err
    } finally {
      setIsLoading(false)
    }
  }, [setIsLoading, setError])

  const getMyInvestigations = useCallback(async () => {
    setIsLoading(true)
    setError(null)
    try {
      const data = await investigationClient.get<Investigation[]>('/investigations/mine')
      setInvestigations(data)
      return data
    } catch (err: any) {
      const message = err.response?.data?.detail || 'Failed to fetch investigations'
      setError(message)
      throw err
    } finally {
      setIsLoading(false)
    }
  }, [setIsLoading, setError])

  const createInvestigation = useCallback(
    async (request: CreateInvestigationRequest) => {
      setIsLoading(true)
      setError(null)
      try {
        const data = await investigationClient.post<Investigation, CreateInvestigationRequest>('/investigations', request)
        setInvestigations((prev) => [...prev, data])
        return data
      } catch (err: any) {
        const message = err.response?.data?.detail || 'Failed to create investigation'
        setError(message)
        throw err
      } finally {
        setIsLoading(false)
      }
    },
    [setIsLoading, setError]
  )

  const updateInvestigation = useCallback(
    async (investigationId: string, request: UpdateInvestigationRequest) => {
      setIsLoading(true)
      setError(null)
      try {
        const data = await investigationClient.patch<Investigation, UpdateInvestigationRequest>(
          `/investigations/${investigationId}`,
          request
        )
        setCurrentInvestigation(data)
        setInvestigations((prev) => prev.map((inv) => (inv.investigationId === investigationId ? data : inv)))
        return data
      } catch (err: any) {
        const message = err.response?.data?.detail || 'Failed to update investigation'
        setError(message)
        throw err
      } finally {
        setIsLoading(false)
      }
    },
    [setIsLoading, setError]
  )

  const submitAccusation = useCallback(
    async (investigationId: string, request: SubmitAccusationRequest) => {
      setIsLoading(true)
      setError(null)
      try {
        const data = await investigationClient.post<Investigation, SubmitAccusationRequest>(
          `/investigations/${investigationId}/accusations`,
          request
        )
        setCurrentInvestigation(data)
        setInvestigations((prev) => prev.map((inv) => (inv.investigationId === investigationId ? data : inv)))
        return data
      } catch (err: any) {
        const message = err.response?.data?.detail || 'Failed to submit accusation'
        setError(message)
        throw err
      } finally {
        setIsLoading(false)
      }
    },
    [setIsLoading, setError]
  )

  return {
    investigations,
    currentInvestigation,
    getInvestigation,
    getMyInvestigations,
    createInvestigation,
    updateInvestigation,
    submitAccusation,
  }
}
