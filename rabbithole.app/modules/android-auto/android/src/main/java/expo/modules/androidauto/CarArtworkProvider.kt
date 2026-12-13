package expo.modules.androidauto

import android.content.ContentProvider
import android.content.ContentValues
import android.content.Context
import android.content.Intent
import android.database.Cursor
import android.net.Uri
import android.os.ParcelFileDescriptor
import okhttp3.Request
import java.io.File
import java.io.FileNotFoundException
import java.io.IOException
import java.security.MessageDigest

/**
 * Serves cover art to Android Auto as content:// links. The car's media app can't send the user's token, so it
 * reads covers through this provider and the provider downloads them, signed in as the car service
 */
class CarArtworkProvider : ContentProvider() {
  override fun onCreate(): Boolean = true

  override fun openFile(uri: Uri, mode: String): ParcelFileDescriptor {
    val context = context ?: throw FileNotFoundException(uri.toString())
    val coverArtId = coverArtId(uri) ?: throw FileNotFoundException(uri.toString())
    val file = File(cacheDir(context), "${safeName(coverArtId)}.img")

    if (!file.exists()) {
      download(context, coverArtId, file)
    }

    return ParcelFileDescriptor.open(file, ParcelFileDescriptor.MODE_READ_ONLY)
  }

  override fun getType(uri: Uri): String = "image/*"

  override fun query(uri: Uri, projection: Array<out String>?, selection: String?, selectionArgs: Array<out String>?, sortOrder: String?): Cursor? = null

  override fun insert(uri: Uri, values: ContentValues?): Uri? = null

  override fun delete(uri: Uri, selection: String?, selectionArgs: Array<out String>?): Int = 0

  override fun update(uri: Uri, values: ContentValues?, selection: String?, selectionArgs: Array<out String>?): Int = 0

  private fun download(context: Context, coverArtId: String, file: File) {
    try {
      val url = CarGraph.api(context).coverArtUrl(coverArtId, SIZE)
      CarGraph.streamClient(context).newCall(Request.Builder().url(url).build()).execute().use { response ->
        val body = response.body
        if (!response.isSuccessful || body == null) {
          throw FileNotFoundException("Cover $coverArtId returned ${response.code}")
        }

        // Written beside the cache file then renamed, so a cut-off download is never served
        val partial = File(file.parentFile, "${file.name}.part")
        partial.outputStream().use { body.byteStream().copyTo(it) }
        partial.renameTo(file)
      }
      trim(file.parentFile)
    } catch (e: IOException) {
      throw FileNotFoundException(e.message)
    }
  }

  /** Keeps the newest covers; the car only ever shows a screenful at a time */
  private fun trim(directory: File?) {
    val files = directory?.listFiles()?.sortedByDescending { it.lastModified() } ?: return
    files.drop(MAX_FILES).forEach { it.delete() }
  }

  companion object {
    private const val PATH = "cover"
    private const val SIZE = 512
    private const val MAX_FILES = 300

    /** The packages that draw the car's media screens and so need to read covers */
    private val CAR_PACKAGES = listOf(
      "com.google.android.projection.gearhead",
      "com.android.car.media",
      "com.google.android.apps.automotive.media"
    )

    fun uri(context: Context, coverArtId: String): Uri =
      Uri.Builder()
        .scheme("content")
        .authority("${context.packageName}.carartwork")
        .appendPath(PATH)
        .appendPath(coverArtId)
        .build()

    /** The provider isn't exported, so each reader gets permission for the links it's handed */
    fun grant(context: Context, uri: Uri, browserPackage: String?) {
      (CAR_PACKAGES + listOfNotNull(browserPackage)).distinct().forEach { target ->
        try {
          context.grantUriPermission(target, uri, Intent.FLAG_GRANT_READ_URI_PERMISSION)
        } catch (e: Exception) {
          // That package isn't on this phone
        }
      }
    }

    private fun coverArtId(uri: Uri): String? {
      val segments = uri.pathSegments
      return if (segments.size == 2 && segments[0] == PATH) segments[1] else null
    }

    private fun cacheDir(context: Context): File = File(context.cacheDir, "car-artwork").apply { mkdirs() }

    /** Cover ids come from Navidrome; keep the file name to safe characters whatever they hold */
    private fun safeName(coverArtId: String): String =
      if (coverArtId.matches(Regex("[A-Za-z0-9_-]{1,100}"))) {
        coverArtId
      } else {
        MessageDigest.getInstance("SHA-256").digest(coverArtId.toByteArray()).joinToString("") { "%02x".format(it) }
      }
  }
}
