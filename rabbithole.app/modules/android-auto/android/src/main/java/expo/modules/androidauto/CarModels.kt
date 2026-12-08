package expo.modules.androidauto

import org.json.JSONArray
import org.json.JSONObject

/** A string property that may be missing or JSON null; org.json's optString would turn null into "null" */
internal fun JSONObject.stringOrNull(key: String): String? =
  if (!has(key) || isNull(key)) null else getString(key)

internal fun JSONArray?.objects(): List<JSONObject> =
  if (this == null) emptyList() else (0 until length()).map { getJSONObject(it) }

/**
 * One song as the Rabbithole API returns it (SongItem). The JSON is kept as it came, so the app can take the
 * queue back from the car without another request
 */
data class CarSong(
  val id: String,
  val title: String,
  val artistName: String,
  val albumName: String,
  val albumId: String?,
  val coverArtId: String?,
  val durationSeconds: Int,
  val json: JSONObject
) {
  companion object {
    fun from(json: JSONObject) = CarSong(
      id = json.getString("id"),
      title = json.optString("title"),
      artistName = json.optString("artistName"),
      albumName = json.optString("albumName"),
      albumId = json.stringOrNull("albumId"),
      coverArtId = json.stringOrNull("coverArtId"),
      durationSeconds = json.optInt("durationSeconds"),
      json = json
    )

    fun list(array: JSONArray?): List<CarSong> = array.objects().map(::from)
  }
}

data class CarAlbum(val id: String, val name: String, val artistName: String, val coverArtId: String?) {
  companion object {
    fun from(json: JSONObject) = CarAlbum(
      id = json.getString("id"),
      name = json.optString("name"),
      artistName = json.optString("artistName"),
      coverArtId = json.stringOrNull("coverArtId")
    )

    fun list(array: JSONArray?): List<CarAlbum> = array.objects().map(::from)
  }
}

data class CarPlaylist(val id: String, val name: String, val coverArtId: String?, val songCount: Int) {
  companion object {
    fun from(json: JSONObject) = CarPlaylist(
      id = json.getString("id"),
      name = json.optString("name"),
      coverArtId = json.stringOrNull("coverArtId"),
      songCount = json.optInt("songCount")
    )

    fun list(array: JSONArray?): List<CarPlaylist> = array.objects().map(::from)
  }
}

/** An album or playlist from Home's "Recently played" */
data class CarRecent(val isPlaylist: Boolean, val id: String, val name: String, val subtitle: String, val coverArtId: String?) {
  companion object {
    fun from(json: JSONObject) = CarRecent(
      isPlaylist = json.optString("kind") == "Playlist",
      id = json.getString("id"),
      name = json.optString("name"),
      subtitle = json.optString("subtitle"),
      coverArtId = json.stringOrNull("coverArtId")
    )
  }
}

data class CarHome(val recentlyPlayed: List<CarRecent>, val recentlyAdded: List<CarAlbum>)

data class CarPlayQueue(val songs: List<CarSong>, val currentSongId: String?, val positionMs: Long)

data class CarSearchResult(val songs: List<CarSong>, val albums: List<CarAlbum>)
