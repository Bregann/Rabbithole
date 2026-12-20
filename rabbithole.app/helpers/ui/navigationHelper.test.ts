import { describe, expect, it } from 'vitest'
import { activeDestination, navDestinations } from './navigationHelper'

describe('activeDestination', () => {
  it.each([
    ['/', undefined, 'home'],
    ['/stations', undefined, 'radio'],
    ['/discover', undefined, 'discover'],
    ['/library', 'playlists', 'playlists'],
    ['/library', 'albums', 'library'],
    ['/podcasts', undefined, 'podcasts'],
    ['/album/1', undefined, null],
  ])('highlights the right button on %s', (pathname, view, expected) => {
    expect(activeDestination(pathname, view)).toBe(expected)
  })
})

describe('navDestinations', () => {
  it('puts Radio on the desktop rail but not the phone tab bar', () => {
    const radio = navDestinations.find((item) => item.id === 'radio')
    expect(radio).toMatchObject({ label: 'Radio', icon: 'radio', onRail: true, onTabBar: false })
  })
})
