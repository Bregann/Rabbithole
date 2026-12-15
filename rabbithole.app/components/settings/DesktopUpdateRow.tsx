import Button from '@/components/common/Button'
import SettingRow from '@/components/settings/SettingRow'
import { desktopUpdateAction, desktopUpdateHint } from '@/helpers/ui/desktopUpdateHelper'
import { DesktopUpdateStatus } from '@/interfaces/desktop/DesktopBridge'

interface DesktopUpdateRowProps {
  status: DesktopUpdateStatus
  onCheck: () => void
  onInstall: () => void
}

/** The desktop app's version, how updating it is going, and the button to check or to restart into the update */
export default function DesktopUpdateRow({ status, onCheck, onInstall }: DesktopUpdateRowProps) {
  const action = desktopUpdateAction(status)

  return (
    <SettingRow label={`Version ${status.version}`} hint={desktopUpdateHint(status)} inline>
      {action === 'install' && <Button label="Restart to update" icon="refresh" variant="primary" onPress={onInstall} />}
      {(action === 'check' || action === 'busy') && <Button label="Check for updates" icon="download" loading={action === 'busy'} onPress={onCheck} />}
    </SettingRow>
  )
}
