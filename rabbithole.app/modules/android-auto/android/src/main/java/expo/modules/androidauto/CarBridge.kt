package expo.modules.androidauto

import android.content.Context
import android.os.Handler
import android.os.Looper
import android.util.Log
import java.lang.ref.WeakReference
import java.util.concurrent.Future
import java.util.concurrent.FutureTask
import java.util.concurrent.TimeUnit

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

  internal fun carConnected() {
    handler.post { onCarConnected?.invoke() }
  }

  /**
   * Hands the app's queue to the car. False when there's nothing to hand to (the car service isn't running), or
   * when the car's own queue is the newer one: it has played since the app last took the queue back, or is
   * playing now. Android Auto reconnects now and then during a drive, and the app (in the background since the
   * drive began) would otherwise put the car back where the phone was when the drive started
   */
  fun handOff(context: Context, songs: List<CarSong>, index: Int, positionMs: Long, play: Boolean): Boolean {
    if (songs.isEmpty() || CarGraph.store(context).queueChangedInCar) {
      return false
    }

    return onMain {
      val carService = service?.get() ?: return@onMain false
      if (carService.player?.isPlaying == true) {
        return@onMain false
      }
      carService.handOff(songs, index, positionMs, play)
      true
    }
  }

  /**
   * The app is back in front. If the car played since the app last had the queue, and isn't playing now, the
   * car's queue is saved and its player stopped; true tells the app to load the saved queue. A car still
   * playing keeps the queue
   */
  fun takeBack(context: Context): Boolean {
    val store = CarGraph.store(context)
    if (!store.queueChangedInCar) {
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
}
