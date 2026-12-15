import { DesktopUpdateStatus } from '@/interfaces/desktop/DesktopBridge'
import { describe, expect, it } from 'vitest'
import { desktopUpdateAction, desktopUpdateHint } from './desktopUpdateHelper'

const status = (changes: Partial<DesktopUpdateStatus>): DesktopUpdateStatus => ({
  version: '2026.1215.1', state: 'idle', newVersion: null, percent: null, checkedAt: null, ...changes,
})

describe('desktopUpdateHint', () => {
  it('shows how far a download has got', () => {
    expect(desktopUpdateHint(status({ state: 'downloading', newVersion: '2026.1216.1', percent: 42 }))).toBe('Downloading version 2026.1216.1 (42%)')
  })

  it('names the version waiting to install', () => {
    expect(desktopUpdateHint(status({ state: 'ready', newVersion: '2026.1216.1' }))).toBe('Version 2026.1216.1 is ready. Restart Rabbithole to finish updating')
  })

  it('says when it\'s up to date', () => {
    expect(desktopUpdateHint(status({ state: 'upToDate' }))).toBe('You have the latest version')
  })
})

describe('desktopUpdateAction', () => {
  it('checks when nothing is happening, including after a failed check', () => {
    expect(desktopUpdateAction(status({ state: 'idle' }))).toBe('check')
    expect(desktopUpdateAction(status({ state: 'upToDate' }))).toBe('check')
    expect(desktopUpdateAction(status({ state: 'failed' }))).toBe('check')
  })

  it('waits while checking or downloading', () => {
    expect(desktopUpdateAction(status({ state: 'checking' }))).toBe('busy')
    expect(desktopUpdateAction(status({ state: 'downloading', percent: 10 }))).toBe('busy')
  })

  it('installs a downloaded update', () => {
    expect(desktopUpdateAction(status({ state: 'ready', newVersion: '2026.1216.1' }))).toBe('install')
  })

  it('offers nothing in a copy that can\'t update', () => {
    expect(desktopUpdateAction(status({ state: 'unavailable' }))).toBe('none')
  })
})
