import { join } from 'path'

// Discord listens on the first free one of ten
const PIPE_COUNT = 10

/** Where a running Discord listens, in the order to try them */
export function discordPipePaths(): string[] {
  const numbers = Array.from({ length: PIPE_COUNT }, (_, index) => index)

  if (process.platform === 'win32') {
    return numbers.map((number) => `\\\\?\\pipe\\discord-ipc-${number}`)
  }

  const { XDG_RUNTIME_DIR, TMPDIR, TMP, TEMP } = process.env
  const base = XDG_RUNTIME_DIR ?? TMPDIR ?? TMP ?? TEMP ?? '/tmp'
  // Flatpak and Snap installs put the socket in their own folder
  const folders = [base, join(base, 'app', 'com.discordapp.Discord'), join(base, 'snap.discord')]

  return folders.flatMap((folder) => numbers.map((number) => join(folder, `discord-ipc-${number}`)))
}
