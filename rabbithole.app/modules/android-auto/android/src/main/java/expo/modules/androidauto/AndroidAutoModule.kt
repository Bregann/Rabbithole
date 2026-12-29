package expo.modules.androidauto

import expo.modules.kotlin.exception.Exceptions
import expo.modules.kotlin.modules.Module
import expo.modules.kotlin.modules.ModuleDefinition
import org.json.JSONObject

/**
 * The app's side of Android Auto: links the car service to the signed-in user, hands it the queue when the car
 * connects and takes the queue back when the phone is picked up
 */
class AndroidAutoModule : Module() {
  private val context
    get() = appContext.reactContext ?: throw Exceptions.ReactContextLost()

  override fun definition() = ModuleDefinition {
    Name("AndroidAuto")

    Events(CAR_CONNECTED)

    OnStartObserving {
      CarBridge.onCarConnected = { sendEvent(CAR_CONNECTED, emptyMap<String, Any?>()) }
    }

    OnStopObserving {
      CarBridge.onCarConnected = null
    }

    AsyncFunction("isLinked") {
      CarGraph.api(context).isLinked()
    }

    AsyncFunction("link") { apiUrl: String, accessToken: String, refreshToken: String, quality: String ->
      CarGraph.store(context).save(CarSession(apiUrl, quality, accessToken, refreshToken))
    }

    AsyncFunction("setQuality") { quality: String ->
      CarGraph.store(context).setQuality(quality)
    }

    AsyncFunction("setTargetLoudness") { target: Double? ->
      CarBridge.setTargetLoudness(context, target)
    }

    AsyncFunction("unlink") {
      CarBridge.unlink(context)
    }

    AsyncFunction("handOff") { songs: List<Map<String, Any?>>, index: Int, positionMs: Double, play: Boolean ->
      CarBridge.handOff(context, songs.map { CarSong.from(JSONObject(it)) }, index, positionMs.toLong(), play)
    }

    AsyncFunction("takeBack") {
      CarBridge.takeBack(context)
    }
  }

  private companion object {
    const val CAR_CONNECTED = "onCarConnected"
  }
}
