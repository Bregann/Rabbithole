package expo.modules.volumelevels

import android.media.audiofx.LoudnessEnhancer
import android.util.Log
import androidx.media3.common.C
import androidx.media3.common.MediaItem
import androidx.media3.common.Player
import androidx.media3.common.util.UnstableApi
import androidx.media3.exoplayer.ExoPlayer
import kotlin.math.min
import kotlin.math.pow
import kotlin.math.roundToInt

/**
 * Plays every song in a player at its own gain, changing over as each one starts. A song is turned down with the
 * player's volume; turning one up past full volume takes Android's LoudnessEnhancer, which holds its peaks down so it
 * doesn't distort. Used by the app's player and the car's. Main thread only
 */
@UnstableApi
class SongLeveller(private val player: ExoPlayer, private val keyOf: (MediaItem) -> String?) : Player.Listener {
  private var gains: Map<String, Double> = emptyMap()
  private var volume = 1f
  private var levelledVolume = player.volume
  private var enhancer: LoudnessEnhancer? = null

  init {
    player.addListener(this)
  }

  /** Gains in dB, by the key keyOf gives a song. One that isn't there plays as it is */
  fun apply(gains: Map<String, Double>, volume: Float = 1f) {
    this.gains = gains
    this.volume = volume
    level(player.currentMediaItem)
  }

  fun release() {
    player.removeListener(this)
    releaseEnhancer()
  }

  override fun onMediaItemTransition(mediaItem: MediaItem?, reason: Int) = level(mediaItem)

  /** An enhancer belongs to one audio session, so a new session needs a new one */
  override fun onAudioSessionIdChanged(audioSessionId: Int) {
    releaseEnhancer()
    level(player.currentMediaItem)
  }

  /**
   * expo-audio puts back the volume it remembers (full) after a call or another app's sound has interrupted, which
   * would play a turned-down song loud
   */
  override fun onVolumeChanged(volume: Float) {
    if (volume != levelledVolume) {
      player.volume = levelledVolume
    }
  }

  private fun level(mediaItem: MediaItem?) {
    val gainDb = mediaItem?.let(keyOf)?.let(gains::get) ?: 0.0
    boost(gainDb)
    levelledVolume = volume * 10.0.pow(min(0.0, gainDb) / 20).toFloat()
    player.volume = levelledVolume
  }

  private fun boost(gainDb: Double) {
    if (gainDb <= 0 && enhancer == null) {
      return
    }

    try {
      val enhancer = enhancer ?: createEnhancer() ?: return
      if (gainDb > 0) {
        enhancer.setTargetGain((gainDb * MILLIBELS_PER_DB).roundToInt())
      }
      enhancer.setEnabled(gainDb > 0)
    } catch (e: RuntimeException) {
      // Some devices have no effects, or take them back: the song plays at its own volume
      Log.w(TAG, "Couldn't turn the song up", e)
      releaseEnhancer()
    }
  }

  private fun createEnhancer(): LoudnessEnhancer? {
    val sessionId = player.audioSessionId

    // Not known until the player has set its audio up; onAudioSessionIdChanged comes once it is
    if (sessionId == C.AUDIO_SESSION_ID_UNSET) {
      return null
    }

    return LoudnessEnhancer(sessionId).also { enhancer = it }
  }

  private fun releaseEnhancer() {
    enhancer?.release()
    enhancer = null
  }

  companion object {
    private const val TAG = "SongLeveller"
    private const val MILLIBELS_PER_DB = 100
    private const val MAX_BOOST_DB = 12.0

    /**
     * How far to turn a song up (or down) to reach the target loudness, both in LUFS. The app works its own out the
     * same way (player/songGain.ts): change both together
     */
    fun gainDb(loudness: Double?, target: Double?): Double =
      if (loudness == null || target == null) 0.0 else min(MAX_BOOST_DB, target - loudness)
  }
}
