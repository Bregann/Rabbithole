import { desktopBridge } from '@/cast/desktop/desktopBridge'
import { usePlayer } from '@/context/playerContext'
import { toTaskbarPlayback } from '@/helpers/ui/taskbarHelper'
import { useEffect, useRef } from 'react'

const taskbar = desktopBridge?.taskbar ?? null

/**
 * Previous, play/pause and next on the window's thumbnail in the Windows taskbar, in the desktop app: keeps them
 * showing what's playing and plays through the player when one is pressed
 */
export function useTaskbarControls() {
  const player = usePlayer()
  const { currentSong, isPlaying, index, queue, repeat } = player
  const playerRef = useRef(player)
  const hasSong = currentSong !== null

  useEffect(() => {
    playerRef.current = player
  })

  useEffect(() => {
    if (taskbar === null) {
      return
    }

    taskbar.setPlayback(toTaskbarPlayback({ hasSong, isPlaying, index, queueLength: queue.length, repeat })).catch(() => {})
  }, [hasSong, isPlaying, index, queue.length, repeat])

  useEffect(() => {
    if (taskbar === null) {
      return
    }

    const stop = taskbar.onCommand((command) => {
      switch (command) {
        case 'previous':
          return playerRef.current.previous()
        case 'togglePlay':
          return playerRef.current.togglePlay()
        case 'next':
          return playerRef.current.next()
      }
    })

    return () => {
      stop()
      taskbar.setPlayback(null).catch(() => {})
    }
  }, [])
}
