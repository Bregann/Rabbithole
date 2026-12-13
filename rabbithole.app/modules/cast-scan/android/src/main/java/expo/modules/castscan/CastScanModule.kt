package expo.modules.castscan

import android.content.Context
import android.util.Log
import androidx.mediarouter.media.MediaRouteSelector
import androidx.mediarouter.media.MediaRouter
import com.google.android.gms.cast.CastDevice
import com.google.android.gms.cast.framework.CastContext
import expo.modules.kotlin.exception.Exceptions
import expo.modules.kotlin.functions.Queues
import expo.modules.kotlin.modules.Module
import expo.modules.kotlin.modules.ModuleDefinition

/**
 * Finds Cast devices and starts a cast on one. react-native-google-cast's discovery does nothing on Android but
 * listen passively, and its device list drops routes it can't read a CastDevice from and devices that are already
 * casting something else, so speakers Android's own output switcher shows never reached the app. This scans
 * actively, reports every Cast route, and selects a route the same way the Cast button does: the Cast SDK then
 * starts the session, which the app picks up through react-native-google-cast's SessionManager
 */
class CastScanModule : Module() {
  private val context: Context
    get() = appContext.reactContext ?: throw Exceptions.ReactContextLost()

  private val callback = object : MediaRouter.Callback() {
    override fun onRouteAdded(router: MediaRouter, route: MediaRouter.RouteInfo) = devicesChanged(router)
    override fun onRouteRemoved(router: MediaRouter, route: MediaRouter.RouteInfo) = devicesChanged(router)
    override fun onRouteChanged(router: MediaRouter, route: MediaRouter.RouteInfo) = devicesChanged(router)
  }

  /** Set while scanning */
  private var selector: MediaRouteSelector? = null

  override fun definition() = ModuleDefinition {
    Name("CastScan")

    Events(DEVICES_CHANGED)

    // MediaRouter must be used on the main thread
    AsyncFunction("start") {
      start()
    }.runOnQueue(Queues.MAIN)

    AsyncFunction("stop") {
      stop()
    }.runOnQueue(Queues.MAIN)

    AsyncFunction("getDevices") {
      val selector = selector ?: castSelector()
      if (selector == null) emptyList() else devices(MediaRouter.getInstance(context), selector)
    }.runOnQueue(Queues.MAIN)

    AsyncFunction("select") { routeId: String ->
      select(routeId)
    }.runOnQueue(Queues.MAIN)
  }

  private fun castSelector(): MediaRouteSelector? = try {
    @Suppress("DEPRECATION")
    CastContext.getSharedInstance(context).mergedSelector
  } catch (e: Exception) {
    Log.w(TAG, "Cast isn't available on this phone", e)
    null
  }

  private fun start() {
    if (selector != null) {
      return
    }

    val castSelector = castSelector() ?: return
    val router = MediaRouter.getInstance(context)

    router.addCallback(castSelector, callback, MediaRouter.CALLBACK_FLAG_PERFORM_ACTIVE_SCAN)
    selector = castSelector

    // Devices found by an earlier scan (or by the system) are there already
    devicesChanged(router)
  }

  private fun stop() {
    if (selector == null) {
      return
    }

    MediaRouter.getInstance(context).removeCallback(callback)
    selector = null
  }

  private fun select(routeId: String): Boolean {
    val router = MediaRouter.getInstance(context)
    val route = router.routes.firstOrNull { it.id == routeId }

    if (route == null || !route.isEnabled) {
      Log.w(TAG, "Route $routeId isn't there any more")
      return false
    }

    router.selectRoute(route)
    return true
  }

  private fun devicesChanged(router: MediaRouter) {
    val selector = selector ?: return
    sendEvent(DEVICES_CHANGED, mapOf("devices" to devices(router, selector)))
  }

  private fun devices(router: MediaRouter, selector: MediaRouteSelector): List<Map<String, Any?>> {
    val routes = router.routes

    // Logged so a speaker that doesn't show up can be looked into with `adb logcat -s CastScan`
    Log.i(TAG, "Routes: ${routes.joinToString { describe(it, selector) }}")

    // A speaker can show up as more than one route (e.g. while it's casting); keep one per speaker
    return routes.filter { isCastDevice(it, selector) }
      .map { toDevice(it) }
      .distinctBy { it["deviceId"] ?: it["routeId"] }
  }

  private fun isCastDevice(route: MediaRouter.RouteInfo, selector: MediaRouteSelector) =
    !route.isDefaultOrBluetooth &&
      route.isEnabled &&
      route.matchesSelector(selector) &&
      route.playbackType == MediaRouter.RouteInfo.PLAYBACK_TYPE_REMOTE &&
      // Each speaker in a group also appears as a member route; the speaker's own route is listed separately
      route.description != MULTIZONE_MEMBER

  private fun toDevice(route: MediaRouter.RouteInfo): Map<String, Any?> {
    val castDevice = CastDevice.getFromBundle(route.extras)

    return mapOf(
      "routeId" to route.id,
      "deviceId" to castDevice?.deviceId,
      "name" to (castDevice?.friendlyName ?: route.name),
      "model" to castDevice?.modelName,
      "hasScreen" to (castDevice?.hasCapability(CastDevice.CAPABILITY_VIDEO_OUT) ?: false),
    )
  }

  private fun describe(route: MediaRouter.RouteInfo, selector: MediaRouteSelector): String {
    val flags = listOfNotNull(
      "type ${route.playbackType}",
      if (route.matchesSelector(selector)) "cast" else "not cast",
      if (CastDevice.getFromBundle(route.extras) != null) "device" else "no device",
      if (route.isDefaultOrBluetooth) "default" else null,
      if (route.isEnabled) null else "disabled",
      if (route.isSelected) "selected" else null,
      route.description,
    )

    return "${route.name} (${flags.joinToString()})"
  }

  private companion object {
    const val TAG = "CastScan"
    const val DEVICES_CHANGED = "onDevicesChanged"
    const val MULTIZONE_MEMBER = "Google Cast Multizone Member"
  }
}
