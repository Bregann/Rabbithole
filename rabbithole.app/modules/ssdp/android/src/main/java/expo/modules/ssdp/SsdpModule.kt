package expo.modules.ssdp

import android.content.Context
import android.net.wifi.WifiManager
import expo.modules.kotlin.exception.Exceptions
import expo.modules.kotlin.modules.Module
import expo.modules.kotlin.modules.ModuleDefinition

/** SSDP search for UPnP casting (Sonos, DLNA renderers): a React Native app can't send UDP itself */
class SsdpModule : Module() {
  private val context
    get() = appContext.reactContext ?: throw Exceptions.ReactContextLost()

  override fun definition() = ModuleDefinition {
    Name("Ssdp")

    // Async functions run on a background queue, so the blocking search is fine here
    AsyncFunction("search") { searchTargets: List<String>, timeoutMs: Int ->
      withMulticastLock { SsdpSearch().search(searchTargets, timeoutMs).map(SsdpReply::toMap) }
    }
  }

  /** Many phones filter multicast on Wi-Fi to save power; the lock lets the replies through while searching */
  private fun <T> withMulticastLock(work: () -> T): T {
    val wifi = context.applicationContext.getSystemService(Context.WIFI_SERVICE) as? WifiManager
    val lock = wifi?.createMulticastLock("rabbithole-ssdp")?.apply { setReferenceCounted(false) }

    return try {
      lock?.acquire()
      work()
    } finally {
      lock?.release()
    }
  }
}
