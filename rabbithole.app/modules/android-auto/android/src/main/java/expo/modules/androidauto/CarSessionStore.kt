package expo.modules.androidauto

import android.content.Context

/** Where the car service signs in: the API's address, the stream quality and its own tokens (encrypted) */
data class CarSession(val apiUrl: String, val quality: String, val accessToken: String, val refreshToken: String)

/**
 * The car service's sign-in, kept apart from the app's. The app links it once (Auth/CreateCarSession) and the
 * service then rotates its own refresh token, so neither signs the other out
 */
class CarSessionStore(context: Context) {
  private val preferences = context.applicationContext.getSharedPreferences(PREFERENCES, Context.MODE_PRIVATE)
  private val cipher = KeystoreCipher(KEY_ALIAS)
  private val lock = Any()

  fun load(): CarSession? = synchronized(lock) {
    val apiUrl = preferences.getString(API_URL, null) ?: return null
    val accessToken = preferences.getString(ACCESS_TOKEN, null)?.let(cipher::decrypt) ?: return null
    val refreshToken = preferences.getString(REFRESH_TOKEN, null)?.let(cipher::decrypt) ?: return null
    CarSession(apiUrl, preferences.getString(QUALITY, null) ?: DEFAULT_QUALITY, accessToken, refreshToken)
  }

  fun save(session: CarSession) = synchronized(lock) {
    preferences.edit()
      .putString(API_URL, session.apiUrl.trimEnd('/'))
      .putString(QUALITY, session.quality)
      .putString(ACCESS_TOKEN, cipher.encrypt(session.accessToken))
      .putString(REFRESH_TOKEN, cipher.encrypt(session.refreshToken))
      .commit()
  }

  fun updateTokens(accessToken: String, refreshToken: String) = synchronized(lock) {
    // commit, not apply: the old refresh token is already revoked, so the new one must be on disk before it's used
    preferences.edit()
      .putString(ACCESS_TOKEN, cipher.encrypt(accessToken))
      .putString(REFRESH_TOKEN, cipher.encrypt(refreshToken))
      .commit()
  }

  fun setQuality(quality: String) = synchronized(lock) {
    preferences.edit().putString(QUALITY, quality).apply()
  }

  fun clear() = synchronized(lock) {
    preferences.edit().clear().commit()
  }

  /** The loudness (LUFS) songs are evened out to, from the app's setting. Null when levelling is off */
  var targetLoudness: Double?
    get() = if (preferences.contains(TARGET_LOUDNESS)) preferences.getFloat(TARGET_LOUDNESS, 0f).toDouble() else null
    set(value) {
      preferences.edit().run { if (value == null) remove(TARGET_LOUDNESS) else putFloat(TARGET_LOUDNESS, value.toFloat()) }.apply()
    }

  /** The car played on since the app last handed it the queue, so the app should load the saved queue */
  var queueChangedInCar: Boolean
    get() = preferences.getBoolean(QUEUE_CHANGED, false)
    set(value) {
      preferences.edit().putBoolean(QUEUE_CHANGED, value).apply()
    }

  private companion object {
    const val PREFERENCES = "rabbithole_car"
    const val KEY_ALIAS = "rabbithole_car_tokens"
    const val API_URL = "apiUrl"
    const val QUALITY = "quality"
    const val ACCESS_TOKEN = "accessToken"
    const val REFRESH_TOKEN = "refreshToken"
    const val QUEUE_CHANGED = "queueChangedInCar"
    const val TARGET_LOUDNESS = "targetLoudness"
    const val DEFAULT_QUALITY = "High"
  }
}
