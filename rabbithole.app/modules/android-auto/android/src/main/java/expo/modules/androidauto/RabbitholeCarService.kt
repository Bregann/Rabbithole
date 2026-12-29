package expo.modules.androidauto

import android.app.PendingIntent
import androidx.media3.common.AudioAttributes
import androidx.media3.common.C
import androidx.media3.common.Player
import androidx.media3.datasource.okhttp.OkHttpDataSource
import androidx.media3.exoplayer.ExoPlayer
import androidx.media3.exoplayer.source.DefaultMediaSourceFactory
import androidx.media3.session.MediaLibraryService
import androidx.media3.session.MediaSession
import com.google.common.util.concurrent.MoreExecutors
import java.util.concurrent.Executors
import java.util.concurrent.Future

/**
 * Rabbithole in the car. Android Auto (and Android Automotive) binds to this service to browse the library and
 * play it. It has its own player and its own sign-in, so it works with the app closed; the app hands it the
 * queue when the car connects and takes it back when the phone is picked up again
 */
class RabbitholeCarService : MediaLibraryService() {
  private val executor = MoreExecutors.listeningDecorator(Executors.newFixedThreadPool(THREADS))
  private var session: MediaLibrarySession? = null
  private var reporter: CarPlaybackReporter? = null
  private var volumeLevels: CarVolumeLevels? = null
  private lateinit var items: CarMediaItems

  override fun onCreate() {
    super.onCreate()
    val api = CarGraph.api(this)
    items = CarMediaItems(this, api)

    val audioAttributes = AudioAttributes.Builder()
      .setUsage(C.USAGE_MEDIA)
      .setContentType(C.AUDIO_CONTENT_TYPE_MUSIC)
      .build()

    // Handling audio focus is what stops this player and the app's own from playing over each other
    val player = ExoPlayer.Builder(this)
      .setMediaSourceFactory(DefaultMediaSourceFactory(OkHttpDataSource.Factory(CarGraph.streamClient(this))))
      .setAudioAttributes(audioAttributes, true)
      .setHandleAudioBecomingNoisy(true)
      .setWakeMode(C.WAKE_MODE_NETWORK)
      .build()

    val builder = MediaLibrarySession.Builder(this, player, CarLibraryCallback(this, api, executor)).setId(SESSION_ID)
    packageManager.getLaunchIntentForPackage(packageName)?.let { launch ->
      builder.setSessionActivity(PendingIntent.getActivity(this, 0, launch, PendingIntent.FLAG_IMMUTABLE or PendingIntent.FLAG_UPDATE_CURRENT))
    }
    session = builder.build()

    reporter = CarPlaybackReporter(player, api, CarGraph.store(this), executor).also { it.start() }
    volumeLevels = CarVolumeLevels(player, api, CarGraph.store(this), executor).also { it.start() }
    CarBridge.attach(this)
  }

  override fun onGetSession(controllerInfo: MediaSession.ControllerInfo): MediaLibrarySession? = session

  override fun onDestroy() {
    CarBridge.detach(this)
    // Closed while it still had a queue (the car went away mid-song): save where it got to, for the phone.
    // The executor finishes what it was given before it shuts down
    reporter?.flush()
    reporter?.release()
    volumeLevels?.release()
    session?.run {
      player.release()
      release()
    }
    session = null
    executor.shutdown()
    super.onDestroy()
  }

  internal val player: Player?
    get() = session?.player

  /** The app's queue, carried on in the car. Runs on the main thread */
  internal fun handOff(songs: List<CarSong>, index: Int, positionMs: Long, play: Boolean) {
    val player = player ?: return
    // The car may have asked to play as it connected (Android Auto's autoplay): it still wants to
    val playInCar = play || player.playWhenReady
    player.setMediaItems(songs.map(items::playable), index.coerceIn(0, songs.size - 1), positionMs)
    player.prepare()
    player.playWhenReady = playInCar
  }

  /** Saves the queue for the app to load. Runs on the main thread; the future finishes once it's saved */
  internal fun flush(): Future<*>? = reporter?.flush()

  /** The app's volume levelling setting changed. Runs on the main thread */
  internal fun targetLoudnessChanged() {
    volumeLevels?.targetChanged()
  }

  /**
   * The app has the queue back: stop and let go of the car's copy, keeping the session. Play in the car then
   * carries on from the saved queue (wherever the phone has got to) rather than the car's old one, and the
   * car's old queue is never saved over the phone's
   */
  internal fun stopPlayback() {
    player?.run {
      pause()
      stop()
      clearMediaItems()
    }
  }

  private companion object {
    const val SESSION_ID = "RabbitholeCar"
    const val THREADS = 3
  }
}
