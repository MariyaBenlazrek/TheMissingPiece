import { useState, useCallback } from 'react'
import { Evidence, Clue, DiscoveredEvidence, CreateEvidenceRequest, CreateClueRequest, RecordEvidenceDiscoveryRequest } from '../types/contracts'
import { evidenceClient } from '../services/apiClient'
import { useLoading } from '../context/LoadingContext'

export const useEvidence = () => {
  const [evidenceList, setEvidenceList] = useState<Evidence[]>([])
  const [clues, setClues] = useState<Clue[]>([])
  const [discoveries, setDiscoveries] = useState<DiscoveredEvidence[]>([])
  const { setIsLoading, setError } = useLoading()

  const getEvidence = useCallback(async (evidenceId: string) => {
    setIsLoading(true)
    setError(null)
    try {
      const data = await evidenceClient.get<Evidence>(`/evidence/${evidenceId}`)
      return data
    } catch (err: any) {
      const message = err.response?.data?.detail || 'Failed to fetch evidence'
      setError(message)
      throw err
    } finally {
      setIsLoading(false)
    }
  }, [setIsLoading, setError])

  const getEvidenceByCaseId = useCallback(async (caseId: string) => {
    setIsLoading(true)
    setError(null)
    try {
      const data = await evidenceClient.get<Evidence[]>(`/evidence?caseId=${caseId}`)
      setEvidenceList(data)
      return data
    } catch (err: any) {
      const message = err.response?.data?.detail || 'Failed to fetch evidence'
      setError(message)
      throw err
    } finally {
      setIsLoading(false)
    }
  }, [setIsLoading, setError])

  const createEvidence = useCallback(
    async (request: CreateEvidenceRequest) => {
      setIsLoading(true)
      setError(null)
      try {
        const data = await evidenceClient.post<Evidence, CreateEvidenceRequest>('/evidence', request)
        setEvidenceList((prev) => [...prev, data])
        return data
      } catch (err: any) {
        const message = err.response?.data?.detail || 'Failed to create evidence'
        setError(message)
        throw err
      } finally {
        setIsLoading(false)
      }
    },
    [setIsLoading, setError]
  )

  const getClue = useCallback(async (clueId: string) => {
    setIsLoading(true)
    setError(null)
    try {
      const data = await evidenceClient.get<Clue>(`/clues/${clueId}`)
      return data
    } catch (err: any) {
      const message = err.response?.data?.detail || 'Failed to fetch clue'
      setError(message)
      throw err
    } finally {
      setIsLoading(false)
    }
  }, [setIsLoading, setError])

  const getCluesByCaseId = useCallback(async (caseId: string) => {
    setIsLoading(true)
    setError(null)
    try {
      const data = await evidenceClient.get<Clue[]>(`/clues?caseId=${caseId}`)
      setClues(data)
      return data
    } catch (err: any) {
      const message = err.response?.data?.detail || 'Failed to fetch clues'
      setError(message)
      throw err
    } finally {
      setIsLoading(false)
    }
  }, [setIsLoading, setError])

  const createClue = useCallback(
    async (request: CreateClueRequest) => {
      setIsLoading(true)
      setError(null)
      try {
        const data = await evidenceClient.post<Clue, CreateClueRequest>('/clues', request)
        setClues((prev) => [...prev, data])
        return data
      } catch (err: any) {
        const message = err.response?.data?.detail || 'Failed to create clue'
        setError(message)
        throw err
      } finally {
        setIsLoading(false)
      }
    },
    [setIsLoading, setError]
  )

  const getDiscoveriesByInvestigation = useCallback(async (investigationId: string) => {
    setIsLoading(true)
    setError(null)
    try {
      const data = await evidenceClient.get<DiscoveredEvidence[]>(`/discoveries/investigation/${investigationId}`)
      setDiscoveries(data)
      return data
    } catch (err: any) {
      const message = err.response?.data?.detail || 'Failed to fetch discoveries'
      setError(message)
      throw err
    } finally {
      setIsLoading(false)
    }
  }, [setIsLoading, setError])

  const recordDiscovery = useCallback(
    async (request: RecordEvidenceDiscoveryRequest) => {
      setIsLoading(true)
      setError(null)
      try {
        const data = await evidenceClient.post<DiscoveredEvidence, RecordEvidenceDiscoveryRequest>('/discoveries', request)
        setDiscoveries((prev) => [...prev, data])
        return data
      } catch (err: any) {
        const message = err.response?.data?.detail || 'Failed to record discovery'
        setError(message)
        throw err
      } finally {
        setIsLoading(false)
      }
    },
    [setIsLoading, setError]
  )

  return {
    evidenceList,
    clues,
    discoveries,
    getEvidence,
    getEvidenceByCaseId,
    createEvidence,
    getClue,
    getCluesByCaseId,
    createClue,
    getDiscoveriesByInvestigation,
    recordDiscovery,
  }
}
