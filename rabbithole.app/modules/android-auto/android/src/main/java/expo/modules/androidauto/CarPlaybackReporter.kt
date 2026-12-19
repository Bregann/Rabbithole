package expo.modules.androidauto

import android.os.Handler
import android.os.Looper
import android.util.Log
import androidx.media3.common.MediaItem
import androidx.media3.common.Player
import java.util.concurrent.ExecutorService
import java.util.concurrent.Future

/**
 * Does for the car player what the app's player context does for its own: scrobbles (now playing, then a
 * listen once half the song or four minutes has been heard), saves the queue so the phone carries on from it,
 * and notes that the car has played since the app last handed over its queue
 */
internal class CarPlaybackReporter(
  private val player: Player,
  private val api: RabbitholeApi,
  private val store: CarSessionStore,
  private val executor: ExecutorService
) : Player.Listener {
  private val handler = Handler(Looper.getMainLooper())

  private var songId: String? = null
  private var durationSeconds = 0.0
  private var lastPositionSeconds = 0.0
  private var listenedSeconds = 0.0
  private var submitted = false
  private var nowPlayingSent = false

  private val tick = object : Runnable {
    override fun run() {
      advance()
      handler.postDelayed(this, TICK_MS)
    }
  }

  private val save = Runnable { saveQueue() }

  fun start() {
    player.addListener(this)
  }

  fun release() {
    handler.removeCallbacksAndMessages(null)
    player.removeListener(this)
  }

  /** Saves the queue now, for when the app takes it back; the future finishes once the server has it */
  fun flush(): Future<*>? {
    handler.removeCallbacks(save)
    return saveQueue()
  }

  override fun onMediaItemTransition(mediaItem: MediaItem?, reason: Int) {
    startTracking(mediaItem)
    scheduleSave()
  }

  override fun onTimelineChanged(timeline: androidx.media3.common.Timeline, reason: Int) {
    if (reason == Player.TIMELINE_CHANGE_REASON_PLAYLIST_CHANGED) {
      scheduleSave()
    }
  }

  override fun onIsPlayingChanged(isPlaying: Boolean) {
    handler.removeCallbacks(tick)

    if (isPlaying) {
      store.queueChangedInCar = true
      sendNowPlaying()
      handler.postDelayed(tick, TICK_MS)
    } else {
      flush()
    }
  }

  override fun onPositionDiscontinuity(oldPosition: Player.PositionInfo, newPosition: Player.PositionInfo, reason: Int) {
    // A seek: the next tick counts from here, not from before the jump. Repeat one starting the song again
    // comes through onMediaItemTransition, which starts a new listen
    if (newPosition.mediaItemIndex == oldPosition.mediaItemIndex) {
      lastPositionSeconds = newPosition.positionMs / 1000.0
    }
  }

  private fun startTracking(mediaItem: MediaItem?) {
    songId = mediaItem?.mediaId?.let(MediaIds::songId)
    durationSeconds = (mediaItem?.mediaMetadata?.durationMs ?: 0L) / 1000.0
    lastPositionSeconds = player.currentPosition / 1000.0
    listenedSeconds = 0.0
    submitted = false
    nowPlayingSent = false

    if (player.isPlaying) {
      sendNowPlaying()
    }
  }

  private fun advance() {
    val position = player.currentPosition / 1000.0
    val delta = position - lastPositionSeconds
    lastPositionSeconds = position

    if (submitted || songId == null) {
      return
    }

    if (delta > 0 && delta < 2) {
      listenedSeconds += delta
    }

    if (listenedSeconds >= minOf(240.0, maxOf(1.0, durationSeconds / 2))) {
      submitted = true
      scrobble(true)
    }
  }

  private fun sendNowPlaying() {
    if (nowPlayingSent || songId == null) {
      return
    }

    nowPlayingSent = true
    scrobble(false)
  }

  private fun scrobble(submission: Boolean) {
    val id = songId ?: return
    executor.execute {
      try {
        api.scrobble(id, submission)
      } catch (e: Exception) {
        Log.w(TAG, "Scrobble failed", e)
      }
    }
  }

  private fun scheduleSave() {
    handler.removeCallbacks(save)
    handler.postDelayed(save, SAVE_DELAY_MS)
  }

  /**
   * Read on the main thread (the player lives there), sent on the executor. Only once the car has played since
   * the app last had the queue: until then the saved queue is the phone's, and newer than anything the car holds
   * (a queue loaded for the system's media controls, or one the app handed over paused)
   */
  private fun saveQueue(): Future<*>? {
    val count = player.mediaItemCount
    if (count == 0 || !store.queueChangedInCar) {
      return null
    }

    val index = player.currentMediaItemIndex
    val start = minOf(maxOf(0, index - 100), maxOf(0, count - MAX_SAVED_QUEUE))
    val end = minOf(count, start + MAX_SAVED_QUEUE)
    val songIds = (start until end).mapNotNull { MediaIds.songId(player.getMediaItemAt(it).mediaId) }
    val currentSongId = player.currentMediaItem?.mediaId?.let(MediaIds::songId)
    val positionMs = player.currentPosition

    return executor.submit {
      try {
        api.savePlayQueue(songIds, currentSongId, positionMs)
      } catch (e: Exception) {
        Log.w(TAG, "Couldn't save the queue", e)
      }
    }
  }

  private companion object {
    const val TAG = "RabbitholeCar"
    const val TICK_MS = 1000L
    const val SAVE_DELAY_MS = 2000L
    const val MAX_SAVED_QUEUE = 1000
  }
}
