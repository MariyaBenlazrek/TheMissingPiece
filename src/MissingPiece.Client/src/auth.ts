import { setting } from './config'
import { UserManager, WebStorageStateStore } from 'oidc-client-ts'

const returnKey = 'missingpiece.return'

// The access token stays in this browser tab. There is no client secret.
export const userManager = new UserManager({
  authority: setting('VITE_OIDC_AUTHORITY'),
  client_id: setting('VITE_OIDC_CLIENT_ID'),
  redirect_uri: `${window.location.origin}/callback`,
  post_logout_redirect_uri: `${window.location.origin}/`,
  response_type: 'code',
  scope: 'openid profile identity.read identity.write cases.read cases.write investigations.read investigations.write evidence.read evidence.write interviews.read interviews.write progress.read',
  userStore: new WebStorageStateStore({ store: sessionStorage }),
})

let pendingSignIn: { query: string; done: Promise<string> } | undefined
let redirecting: Promise<void> | undefined

export function localReturn(state: unknown) {
  return typeof state === 'string' && state.startsWith('/') && !state.startsWith('//') && !state.startsWith('/callback')
    ? state
    : '/'
}

export function pageToRestore() {
  const path = `${window.location.pathname}${window.location.search}`
  return path.startsWith('/callback') ? (sessionStorage.getItem(returnKey) ?? '/') : path
}

/** One Keycloak redirect, shared by every caller, including React's double render. */
export function beginSignIn() {
  if (window.location.pathname.startsWith('/callback')) return Promise.resolve()
  if (!redirecting) {
    const path = pageToRestore()
    sessionStorage.setItem(returnKey, path)
    redirecting = userManager.signinRedirect({ state: path }).catch(error => {
      redirecting = undefined
      throw error
    })
  }
  return redirecting
}

/** Completes the Keycloak redirect once. A stored session survives a failed completion. */
export function finishSignIn() {
  const query = window.location.search
  if (!pendingSignIn || pendingSignIn.query !== query) {
    pendingSignIn = {
      query,
      done: userManager.signinRedirectCallback()
        .then(user => localReturn(user.state ?? sessionStorage.getItem(returnKey)))
        .catch(async () => {
          const user = await userManager.getUser()
          if (!user || user.expired) throw new Error('Sign-in failed')
          return localReturn(sessionStorage.getItem(returnKey))
        }),
    }
  }
  return pendingSignIn.done
}

const identityBase = import.meta.env.DEV ? '' : (setting('VITE_IDENTITY_API') || 'http://localhost:5001')

/** Revokes this device's access token, then drops the local user. A failed call still leaves this device signed out. */
export async function signOut() {
  try {
    const user = await userManager.getUser()
    if (user && !user.expired) {
      await fetch(`${identityBase}/api/users/me/logout`, {
        method: 'POST',
        headers: { Authorization: `Bearer ${user.access_token}` },
      })
    }
  } catch {
    // The token is cleared next, so this tab cannot send it again.
  }
  await userManager.removeUser()
  try {
    await userManager.signoutRedirect({ post_logout_redirect_uri: `${window.location.origin}/` })
  } catch {
    // The stored user is already gone, so this tab cannot send its token again.
  }
}
