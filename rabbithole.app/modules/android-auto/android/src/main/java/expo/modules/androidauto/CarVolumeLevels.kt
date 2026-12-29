package expo.modules.androidauto

import android.os.Handler
import android.os.Looper
import android.util.Log
import androidx.media3.common.MediaItem
import androidx.media3.common.Player
import androidx.media3.common.Timeline
import androidx.media3.exoplayer.ExoPlayer
import expo.modules.volumelevels.SongLeveller
import java.util.concurrent.ExecutorService

/**
 * Evens out the volume of songs in the car, to the loudness chosen in the app. Asks the server how loud the songs
 * coming up are, and again until it has measured them. The app does the same for its own player
 * (hooks/player/useSongLevels). Runs on the main thread, where the player lives
 */
internal class CarVolumeLevels(
  private val player: ExoPlayer,
  private val api: RabbitholeApi,
  private val store: CarSessionStore,
  private val executor: ExecutorService
) : Player.Listener {
  private val handler = Handler(Looper.getMainLooper())
  private val leveller = SongLeveller(player) { MediaIds.songId(it.mediaId) }
  private val loudness = HashMap<String, Double?>()
  private var gains: Map<String, Double> = emptyMap()
  private var asking = false
  private var released = false
  private var retryMs = FIRST_RETRY_MS

  private val ask = Runnable { askForMissing() }

  fun start() {
    player.addListener(this)
  }

  fun release() {
    released = true
    handler.removeCallbacksAndMessages(null)
    player.removeListener(this)
    leveller.release()
  }

  fun targetChanged() {
    applyGains(keepCurrent = false)
    askSoon()
  }

  override fun onMediaItemTransition(mediaItem: MediaItem?, reason: Int) = askSoon()

  override fun onTimelineChanged(timeline: Timeline, reason: Int) {
    if (reason == Player.TIMELINE_CHANGE_REASON_PLAYLIST_CHANGED) {
      askSoon()
    }
  }

  private fun askSoon() {
    retryMs = FIRST_RETRY_MS
    handler.removeCallbacks(ask)
    handler.post(ask)
  }

  private fun askForMissing() {
    val missing = upcoming().filterNot(loudness::containsKey)

    if (asking || missing.isEmpty() || store.targetLoudness == null) {
      return
    }

    asking = true
    executor.execute {
      val levels = try {
        api.songLevels(missing)
      } catch (e: Exception) {
        Log.w(TAG, "Couldn't get the songs' levels", e)
        emptyMap()
      }

      handler.post {
        // The car went away while it was asking
        if (released) {
          return@post
        }

        asking = false
        loudness.putAll(levels)
        applyGains(keepCurrent = player.isPlaying && player.currentPosition > SETTLED_MS)

        // Still being measured, or no connection. Finds nothing to do once they're all known
        handler.removeCallbacks(ask)
        handler.postDelayed(ask, retryMs)
        retryMs = minOf(LAST_RETRY_MS, retryMs * 2)
      }
    }
  }

  /** keepCurrent leaves the current song as it is: while it's playing, its volume would jump */
  private fun applyGains(keepCurrent: Boolean) {
    val target = store.targetLoudness
    val current = player.currentMediaItem?.mediaId?.let(MediaIds::songId)
    val updated = loudness.mapValues { SongLeveller.gainDb(it.value, target) }
    gains = if (keepCurrent && current != null) updated + (current to (gains[current] ?: 0.0)) else updated
    leveller.apply(gains)
  }

  private fun upcoming(): List<String> {
    val index = player.currentMediaItemIndex
    val end = minOf(player.mediaItemCount, index + 1 + LOOK_AHEAD)
    return (index until end).mapNotNull { MediaIds.songId(player.getMediaItemAt(it).mediaId) }.distinct()
  }

  private companion object {
    const val TAG = "RabbitholeCar"
    const val LOOK_AHEAD = 4
    const val SETTLED_MS = 5_000L
    const val FIRST_RETRY_MS = 5_000L
    const val LAST_RETRY_MS = 60_000L
  }
}
