import { desktopBridge } from '@/cast/desktop/desktopBridge'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

// A browser can't send SSDP (UDP) or reach speakers across origins; inside the desktop app, its main process does
export const localNetwork: LocalNetwork | null = desktopBridge?.localNetwork ?? null
