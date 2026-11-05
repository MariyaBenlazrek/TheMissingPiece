import { UserManager, WebStorageStateStore } from 'oidc-client-ts'

// Auth-code + PKCE (oidc-client-ts default). Tokens stay in memory: no client secret, no IdP passwords here.
export const userManager = new UserManager({
  authority: import.meta.env.VITE_OIDC_AUTHORITY,
  client_id: import.meta.env.VITE_OIDC_CLIENT_ID,
  redirect_uri: `${window.location.origin}/callback`,
  response_type: 'code',
  scope: 'openid profile identity.read identity.write cases.read cases.write investigations.read investigations.write evidence.read evidence.write interviews.read interviews.write progress.read',
  userStore: new WebStorageStateStore({ store: new (class {
    private m = new Map<string, string>()
    get length() { return this.m.size }
    clear() { this.m.clear() }
    getItem(k: string) { return this.m.get(k) ?? null }
    key(i: number) { return [...this.m.keys()][i] ?? null }
    removeItem(k: string) { this.m.delete(k) }
    setItem(k: string, v: string) { this.m.set(k, v) }
  })() }),
})
