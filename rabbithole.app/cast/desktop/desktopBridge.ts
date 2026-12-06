import { DesktopBridge } from '@/interfaces/desktop/DesktopBridge'

/** The desktop app's bridge when the web app runs inside it; null in a browser */
export const desktopBridge: DesktopBridge | null =
  typeof window !== 'undefined' ? (window as { rabbitholeDesktop?: DesktopBridge }).rabbitholeDesktop ?? null : null
