package expo.modules.volumelevels

import android.os.Handler
import android.os.Looper
import androidx.media3.common.util.UnstableApi
import androidx.media3.exoplayer.ExoPlayer
import expo.modules.kotlin.functions.Queues
import expo.modules.kotlin.modules.Module
import expo.modules.kotlin.modules.ModuleDefinition
import expo.modules.kotlin.sharedobjects.SharedRef

/**
 * Volume levelling for the app's own player. expo-audio shares its playlist's ExoPlayer with other modules, so this
 * levels that player directly: it changes to the next song's volume as the song starts, with JavaScript asleep
 */
@UnstableApi
class VolumeLevelsModule : Module() {
  private val levellers = mutableMapOf<ExoPlayer, SongLeveller>()

  override fun definition() = ModuleDefinition {
    Name("VolumeLevels")

    // The player must be used on the main thread
    AsyncFunction("apply") { playlist: SharedRef<ExoPlayer>, gains: Map<String, Double>, volume: Double ->
      val leveller = levellers.getOrPut(playlist.ref) {
        SongLeveller(playlist.ref) { it.localConfiguration?.uri?.toString() }
      }
      leveller.apply(gains, volume.toFloat())
    }.runOnQueue(Queues.MAIN)

    OnDestroy {
      Handler(Looper.getMainLooper()).post {
        levellers.values.forEach(SongLeveller::release)
        levellers.clear()
      }
    }
  }
}
