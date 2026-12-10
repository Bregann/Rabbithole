package expo.modules.androidauto

import android.content.Context
import okhttp3.Interceptor
import okhttp3.OkHttpClient
import okhttp3.Response
import java.util.concurrent.TimeUnit

/**
 * The pieces the car service, the artwork provider and the Expo module share. One of each per process, so a token
 * refresh in one is seen by the others
 */
object CarGraph {
  @Volatile private var store: CarSessionStore? = null
  @Volatile private var api: RabbitholeApi? = null
  @Volatile private var streamClient: OkHttpClient? = null

  private val apiClient: OkHttpClient by lazy {
    OkHttpClient.Builder()
      .connectTimeout(15, TimeUnit.SECONDS)
      .readTimeout(30, TimeUnit.SECONDS)
      .build()
  }

  fun store(context: Context): CarSessionStore =
    store ?: synchronized(this) { store ?: CarSessionStore(context.applicationContext).also { store = it } }

  fun api(context: Context): RabbitholeApi =
    api ?: synchronized(this) { api ?: RabbitholeApi(store(context), apiClient).also { api = it } }

  /**
   * The client the player streams through and artwork downloads with. Requests to Rabbithole get the car's
   * token; a 401 refreshes it once and tries again
   */
  fun streamClient(context: Context): OkHttpClient =
    streamClient ?: synchronized(this) {
      streamClient ?: apiClient.newBuilder()
        .readTimeout(60, TimeUnit.SECONDS)
        .addInterceptor(AuthInterceptor(api(context)))
        .build()
        .also { streamClient = it }
    }

  private class AuthInterceptor(private val api: RabbitholeApi) : Interceptor {
    override fun intercept(chain: Interceptor.Chain): Response {
      val request = chain.request()

      if (request.url.host != api.apiHost()) {
        return chain.proceed(request)
      }

      val token = api.currentAccessToken() ?: throw CarSignedOutException()
      val response = chain.proceed(request.newBuilder().header("Authorization", "Bearer $token").build())

      if (response.code != 401) {
        return response
      }

      response.close()
      api.refresh(token)
      val fresh = api.currentAccessToken() ?: throw CarSignedOutException()
      return chain.proceed(request.newBuilder().header("Authorization", "Bearer $fresh").build())
    }
  }
}
