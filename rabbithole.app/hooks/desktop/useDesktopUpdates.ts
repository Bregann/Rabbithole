import { desktopBridge } from '@/cast/desktop/desktopBridge'
import { DesktopUpdateStatus } from '@/interfaces/desktop/DesktopBridge'
import { useEffect, useState } from 'react'

const updates = desktopBridge?.updates ?? null

/** True in a desktop app that can show its version and updates */
export const canShowDesktopUpdates = updates !== null

const check = () => {
  updates?.check().catch(() => {})
}

const install = () => {
  updates?.install().catch(() => {})
}

/**
 * The desktop app's version and how updating it is going, kept current by the app. Null status in a browser, and
 * until the app has answered
 */
export function useDesktopUpdates() {
  const [status, setStatus] = useState<DesktopUpdateStatus | null>(null)

  useEffect(() => {
    if (updates === null) {
      return
    }

    let active = true
    const stop = updates.onStatus(setStatus)

    updates.getStatus()
      .then((current) => {
        if (active) {
          setStatus(current)
        }
      })
      .catch(() => {})

    return () => {
      active = false
      stop()
    }
  }, [])

  return { status, check, install }
}
