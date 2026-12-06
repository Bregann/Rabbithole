// Forwards the phone's port 5070 to the API on this PC, for development builds that load their JavaScript
// through `adb reverse` (the bundle is on localhost, so the app looks for the API on localhost too; see
// helpers/api/native/apiBaseUrl.ts). Over Wi-Fi the app uses the PC's IP instead and this does nothing useful,
// so it never fails the run: no adb, or no phone connected, just prints a note.
import { execFileSync } from 'node:child_process'
import { existsSync } from 'node:fs'
import { join } from 'node:path'

const API_PORT = 5070
const sdk = process.env.ANDROID_HOME ?? process.env.ANDROID_SDK_ROOT
const bundled = sdk ? join(sdk, 'platform-tools', process.platform === 'win32' ? 'adb.exe' : 'adb') : null
const adb = bundled !== null && existsSync(bundled) ? bundled : 'adb'

try {
  execFileSync(adb, ['reverse', `tcp:${API_PORT}`, `tcp:${API_PORT}`], { stdio: 'ignore' })
  console.log(`Forwarded the phone's port ${API_PORT} to the API`)
} catch {
  console.log(`Couldn't forward port ${API_PORT} (no adb or no phone yet); run "adb reverse tcp:${API_PORT} tcp:${API_PORT}" if sign-in can't reach the API`)
}
