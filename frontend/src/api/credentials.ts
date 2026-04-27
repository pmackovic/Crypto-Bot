import { http } from './http'
import type { CredentialView, SaveCredentialRequest } from '@/types/domain'

export async function listCredentials(): Promise<CredentialView[]> {
  const { data } = await http.get<CredentialView[]>('/credentials')
  return data
}

export async function saveCredential(req: SaveCredentialRequest): Promise<CredentialView> {
  const { data } = await http.post<CredentialView>('/credentials', req)
  return data
}

export async function deleteCredential(id: number): Promise<void> {
  await http.delete(`/credentials/${id}`)
}
