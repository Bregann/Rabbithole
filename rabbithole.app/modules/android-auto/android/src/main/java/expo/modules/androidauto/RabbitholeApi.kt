package expo.modules.androidauto

import okhttp3.HttpUrl
import okhttp3.HttpUrl.Companion.toHttpUrl
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import org.json.JSONArray
import org.json.JSONObject
import java.io.IOException

/** The car service isn't linked, or its sign-in has expired; the app links it again next time it's opened */
class CarSignedOutException : IOException("Open Rabbithole on your phone to sign in")

/** The thing asked for doesn't exist (a deleted playlist, say) */
class CarNotFoundException(path: String) : IOException("$path wasn't found")

/**
 * The Rabbithole API, signed in as the car service. Calls block, so they run on the service's background executor.
 * A 401 swaps the refresh token for new tokens once, then retries.
 */
class RabbitholeApi(private val store: CarSessionStore, private val httpClient: OkHttpClient) {
  private val refreshLock = Any()

  fun isLinked(): Boolean = store.load() != null

  fun home(): CarHome {
    val json = getJson("api/Home/GetHome")
    return CarHome(
      recentlyPlayed = json.optJSONArray("recentlyPlayed").objects().map(CarRecent::from),
      recentlyAdded = CarAlbum.list(json.optJSONArray("recentlyAdded"))
    )
  }

  fun playlists(): List<CarPlaylist> = CarPlaylist.list(getJson("api/Playlists/GetPlaylists").optJSONArray("playlists"))

  fun playlistSongs(playlistId: String): List<CarSong> =
    CarSong.list(getJson("api/Playlists/GetPlaylist", "playlistId" to playlistId).optJSONArray("songs"))

  fun recentAlbums(): List<CarAlbum> =
    CarAlbum.list(getJson("api/Library/GetAlbums", "sort" to "RecentlyPlayed", "offset" to "0", "size" to ALBUM_COUNT.toString()).optJSONArray("albums"))

  fun albumSongs(albumId: String): List<CarSong> =
    CarSong.list(getJson("api/Library/GetAlbum", "albumId" to albumId).optJSONArray("songs"))

  fun likedSongs(): List<CarSong> = CarSong.list(getJson("api/Library/GetLikedSongs").optJSONArray("songs"))

  /** source is "Library" or "Liked" */
  fun shuffle(source: String): List<CarSong> = CarSong.list(getJson("api/Home/GetShuffle", "source" to source).optJSONArray("songs"))

  fun search(query: String): CarSearchResult {
    val json = getJson("api/Library/Search", "query" to query)
    return CarSearchResult(CarSong.list(json.optJSONArray("songs")), CarAlbum.list(json.optJSONArray("albums")))
  }

  fun playQueue(): CarPlayQueue {
    val json = getJson("api/Player/GetPlayQueue")
    return CarPlayQueue(CarSong.list(json.optJSONArray("songs")), json.stringOrNull("currentSongId"), json.optLong("positionMs"))
  }

  fun savePlayQueue(songIds: List<String>, currentSongId: String?, positionMs: Long) {
    post(
      "api/Player/SavePlayQueue",
      JSONObject()
        .put("songIds", JSONArray(songIds))
        .put("currentSongId", currentSongId ?: JSONObject.NULL)
        .put("positionMs", positionMs)
    )
  }

  fun scrobble(songId: String, submission: Boolean) {
    post("api/Player/Scrobble", JSONObject().put("songId", songId).put("submission", submission))
  }

  /**
   * How loud each song is, in LUFS (null when it can't be measured). The server measures ones it doesn't know yet;
   * until then they're left out
   */
  fun songLevels(songIds: List<String>): Map<String, Double?> {
    val body = JSONObject().put("songIds", JSONArray(songIds)).put("measureMissing", true)
    return JSONObject(post("api/Player/GetSongLevels", body)).optJSONArray("levels").objects().associate {
      it.getString("songId") to if (it.isNull("loudnessLufs")) null else it.getDouble("loudnessLufs")
    }
  }

  /** For Home's "Recently played" in the app: kind is "Album" or "Playlist" */
  fun recordPlay(kind: String, id: String) {
    post("api/Player/RecordPlay", JSONObject().put("kind", kind).put("id", id))
  }

  /** Revokes the car's refresh token. Signing out goes ahead locally whether or not this reaches the server */
  fun signOut() {
    val session = store.load() ?: return
    val request = Request.Builder()
      .url(url(session, "api/Auth/DeleteUserSession"))
      .post(JSONObject().put("refreshToken", session.refreshToken).toString().toRequestBody(JSON))
      .build()
    try {
      httpClient.newCall(request).execute().close()
    } catch (e: IOException) {
      // The token expires by itself in 30 days
    }
  }

  fun streamUrl(songId: String): String {
    val session = store.load() ?: throw CarSignedOutException()
    return url(session, "api/Player/Stream", "songId" to songId, "quality" to session.quality).toString()
  }

  fun coverArtUrl(coverArtId: String, size: Int): HttpUrl {
    val session = store.load() ?: throw CarSignedOutException()
    return url(session, "api/Library/GetCoverArt", "coverArtId" to coverArtId, "size" to size.toString())
  }

  /** The API's host, so the stream client only signs requests that go to Rabbithole */
  fun apiHost(): String? = store.load()?.apiUrl?.toHttpUrl()?.host

  fun currentAccessToken(): String? = store.load()?.accessToken

  /**
   * Swaps the refresh token for new tokens. Several requests can hit a 401 at once; only the first refreshes, the
   * rest see the access token has already changed and retry with it
   */
  fun refresh(staleAccessToken: String) {
    synchronized(refreshLock) {
      val session = store.load() ?: throw CarSignedOutException()

      if (session.accessToken != staleAccessToken) {
        return
      }

      val request = Request.Builder()
        .url(url(session, "api/Auth/RefreshAppToken"))
        .post(JSONObject().put("refreshToken", session.refreshToken).toString().toRequestBody(JSON))
        .build()

      httpClient.newCall(request).execute().use { response ->
        if (response.code == 400 || response.code == 401) {
          // Revoked or expired: the app links the car again when it's next opened
          store.clear()
          throw CarSignedOutException()
        }

        if (!response.isSuccessful) {
          throw IOException("Rabbithole couldn't refresh the car's sign-in (${response.code})")
        }

        val json = JSONObject(response.body?.string() ?: "{}")
        store.updateTokens(json.getString("accessToken"), json.getString("refreshToken"))
      }
    }
  }

  private fun getJson(path: String, vararg query: Pair<String, String>): JSONObject =
    JSONObject(execute(path, query) { it.get() })

  private fun post(path: String, body: JSONObject): String =
    execute(path, emptyArray()) { it.post(body.toString().toRequestBody(JSON)) }

  private fun execute(
    path: String,
    query: Array<out Pair<String, String>>,
    retried: Boolean = false,
    method: (Request.Builder) -> Request.Builder
  ): String {
    val session = store.load() ?: throw CarSignedOutException()
    val request = method(Request.Builder().url(url(session, path, *query)))
      .header("Authorization", "Bearer ${session.accessToken}")
      .build()

    httpClient.newCall(request).execute().use { response ->
      if (response.code == 401 && !retried) {
        refresh(session.accessToken)
        return execute(path, query, true, method)
      }

      if (response.code == 401) {
        throw CarSignedOutException()
      }

      if (response.code == 404) {
        throw CarNotFoundException(path)
      }

      if (!response.isSuccessful) {
        throw IOException("Rabbithole returned ${response.code} for $path")
      }

      return response.body?.string() ?: ""
    }
  }

  private fun url(session: CarSession, path: String, vararg query: Pair<String, String>): HttpUrl {
    val builder = session.apiUrl.toHttpUrl().newBuilder().addPathSegments(path)
    query.forEach { (name, value) -> builder.addQueryParameter(name, value) }
    return builder.build()
  }

  private companion object {
    val JSON = "application/json".toMediaType()
    const val ALBUM_COUNT = 100
  }
}
