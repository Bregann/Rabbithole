package expo.modules.androidauto

import android.content.Context
import android.os.Handler
import android.os.Looper
import android.util.Log
import java.lang.ref.WeakReference
import java.util.concurrent.CompletableFuture
import java.util.concurrent.Future
import java.util.concurrent.FutureTask
import java.util.concurrent.TimeUnit
import java.util.concurrent.TimeoutException

/**
 * Where the Expo module and the car service meet. The service may not be running (no car connected) and the
 * app may not be (driving with the phone in a pocket), so each side checks for the other
 */
object CarBridge {
  private val handler = Handler(Looper.getMainLooper())

  @Volatile private var service: WeakReference<RabbitholeCarService>? = null

  /** Set while the app is running, so it can hand its queue to the car as soon as the car connects */
  @Volatile var onCarConnected: (() -> Unit)? = null

  internal fun attach(carService: RabbitholeCarService) {
    service = WeakReference(carService)
  }

  internal fun detach(carService: RabbitholeCarService) {
    if (service?.get() === carService) {
      service = null
    }
  }

  /** The app's queue on its way to a car that has just connected; null when the app isn't running to send one */
  @Volatile private var handOver: CompletableFuture<CarPlayQueue?>? = null

  internal fun carConnected() {
    val waiting = if (onCarConnected != null) CompletableFuture<CarPlayQueue?>() else null
    handOver = waiting
    handler.post { onCarConnected?.invoke() }
    // Only for the play that comes with connecting: later on the car resumes from the saved queue
    handler.postDelayed({ if (handOver === waiting) handOver = null }, HAND_OVER_VALID_MS)
  }

  /**
   * The queue the app hands over as the car connects. Android Auto asks for something to play at the same moment,
   * and the saved queue it would otherwise get can be older, and would replace the app's. Null when the car's own
   * queue is the newer one or the app has nothing to hand over. Blocks for a moment: never on the main thread
   */
  internal fun awaitHandOver(context: Context): CarPlayQueue? {
    val waiting = handOver ?: return null

    if (CarGraph.store(context).queueChangedInCar) {
      return null
    }

    return try {
      waiting.get(HAND_OVER_TIMEOUT_MS, TimeUnit.MILLISECONDS)
    } catch (e: TimeoutException) {
      null
    }
  }

  /**
   * Hands the app's queue to the car. False when there's nothing to hand to (the car service isn't running), or
   * when the car's own queue is the newer one: it has played since the app last took the queue back, or is
   * playing now. Android Auto reconnects now and then during a drive, and the app (in the background since the
   * drive began) would otherwise put the car back where the phone was when the drive started
   */
  fun handOff(context: Context, songs: List<CarSong>, index: Int, positionMs: Long, play: Boolean): Boolean {
    val waiting = handOver

    if (songs.isEmpty() || CarGraph.store(context).queueChangedInCar) {
      waiting?.complete(null)
      return false
    }

    val handedOff = onMain {
      val carService = service?.get() ?: return@onMain false
      if (carService.player?.isPlaying == true) {
        return@onMain false
      }
      carService.handOff(songs, index, positionMs, play)
      true
    }

    waiting?.complete(if (handedOff) CarPlayQueue(songs, songs.getOrNull(index)?.id, positionMs) else null)
    return handedOff
  }

  /**
   * The app is back in front. If the car played since the app last had the queue, and isn't playing now, the
   * car's queue is saved and its player stopped; true tells the app to load the saved queue. A car still
   * playing keeps the queue. A queue the car was handed but never played is let go of too: the phone moves on
   * from it, and the car would play it, not the phone's latest, the next time it connects
   */
  fun takeBack(context: Context): Boolean {
    val store = CarGraph.store(context)
    if (!store.queueChangedInCar) {
      onMain {
        val carService = service?.get()
        // Asked to play but still loading: the car is starting it now
        if (carService?.player?.playWhenReady == false) {
          carService.stopPlayback()
        }
      }
      return false
    }

    val pending = onMain {
      val carService = service?.get() ?: return@onMain Pending(stillPlaying = false, save = null)
      val player = carService.player
      if (player?.isPlaying == true) {
        Pending(stillPlaying = true, save = null)
      } else {
        Pending(stillPlaying = false, save = carService.flush())
      }
    }

    if (pending.stillPlaying) {
      return false
    }

    try {
      pending.save?.get(SAVE_TIMEOUT_SECONDS, TimeUnit.SECONDS)
    } catch (e: Exception) {
      Log.w("RabbitholeCar", "The car's queue didn't save in time", e)
    }

    onMain { service?.get()?.stopPlayback() }
    store.queueChangedInCar = false
    return true
  }

  /** The loudness songs are evened out to changed in the app's settings: the car follows, mid-drive too */
  fun setTargetLoudness(context: Context, target: Double?) {
    CarGraph.store(context).targetLoudness = target
    onMain { service?.get()?.targetLoudnessChanged() }
  }

  /** Signs the car service out: revokes its token, forgets it and stops anything playing */
  fun unlink(context: Context) {
    CarGraph.api(context).signOut()
    CarGraph.store(context).clear()
    onMain { service?.get()?.stopPlayback() }
  }

  private class Pending(val stillPlaying: Boolean, val save: Future<*>?)

  /** Runs on the main thread, where the player lives, and waits for the answer */
  private fun <T> onMain(work: () -> T): T {
    if (Looper.myLooper() == Looper.getMainLooper()) {
      return work()
    }
    val task = FutureTask(work)
    handler.post(task)
    return task.get(MAIN_TIMEOUT_SECONDS, TimeUnit.SECONDS)
  }

  private const val SAVE_TIMEOUT_SECONDS = 5L
  private const val MAIN_TIMEOUT_SECONDS = 5L
  private const val HAND_OVER_TIMEOUT_MS = 1500L
  private const val HAND_OVER_VALID_MS = 10_000L
}
