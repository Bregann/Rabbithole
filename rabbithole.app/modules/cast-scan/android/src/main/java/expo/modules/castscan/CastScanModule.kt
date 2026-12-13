package expo.modules.castscan

import android.content.Context
import android.util.Log
import androidx.mediarouter.media.MediaRouter
import com.google.android.gms.cast.framework.CastContext
import expo.modules.kotlin.exception.Exceptions
import expo.modules.kotlin.functions.Queues
import expo.modules.kotlin.modules.Module
import expo.modules.kotlin.modules.ModuleDefinition

/**
 * Makes Android actively look for Cast devices. react-native-google-cast's startDiscovery does nothing on Android
 * and its own MediaRouter callback only listens passively, so new speakers can take minutes to appear. Devices
 * found here show up through the library's DiscoveryManager as usual
 */
class CastScanModule : Module() {
  private val context: Context
    get() = appContext.reactContext ?: throw Exceptions.ReactContextLost()

  /** Only there to ask for the scan; the library's own callback reports the routes */
  private val callback = object : MediaRouter.Callback() {}
  private var scanning = false

  override fun definition() = ModuleDefinition {
    Name("CastScan")

    // MediaRouter must be used on the main thread
    AsyncFunction("start") {
      start()
    }.runOnQueue(Queues.MAIN)

    AsyncFunction("stop") {
      stop()
    }.runOnQueue(Queues.MAIN)
  }

  private fun start() {
    if (scanning) {
      return
    }

    val selector = try {
      @Suppress("DEPRECATION")
      CastContext.getSharedInstance(context).mergedSelector
    } catch (e: Exception) {
      Log.w(TAG, "Cast isn't available on this phone", e)
      null
    } ?: return

    MediaRouter.getInstance(context).addCallback(selector, callback, MediaRouter.CALLBACK_FLAG_PERFORM_ACTIVE_SCAN)
    scanning = true
  }

  private fun stop() {
    if (!scanning) {
      return
    }

    MediaRouter.getInstance(context).removeCallback(callback)
    scanning = false
  }

  private companion object {
    const val TAG = "CastScan"
  }
}
