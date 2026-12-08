import { useDownloadSync } from '@/hooks/downloads/useDownloadSync'

interface DownloadSyncProps {
  username: string
}

/** Keeps downloads in step with Navidrome while someone's signed in. Renders nothing */
export default function DownloadSync({ username }: DownloadSyncProps) {
  useDownloadSync(username)
  return null
}
