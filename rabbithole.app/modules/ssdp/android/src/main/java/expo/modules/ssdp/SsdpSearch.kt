package expo.modules.ssdp

import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.SocketTimeoutException

/** One device's answer to an M-SEARCH */
data class SsdpReply(val location: String, val st: String, val usn: String, val server: String, val address: String) {
  fun toMap(): Map<String, String> = mapOf("location" to location, "st" to st, "usn" to usn, "server" to server, "address" to address)
}

/**
 * An SSDP search (UPnP's discovery): an M-SEARCH multicast for each search target, then every unicast reply that
 * arrives before the timeout. Blocks, so it runs off the main thread
 */
internal class SsdpSearch(private val socketFactory: () -> DatagramSocket = { DatagramSocket(null) }) {
  fun search(searchTargets: List<String>, timeoutMs: Int): List<SsdpReply> {
    val replies = LinkedHashMap<String, SsdpReply>()
    val deadline = System.currentTimeMillis() + timeoutMs

    socketFactory().use { socket ->
      socket.reuseAddress = true
      socket.bind(InetSocketAddress(0))
      val group = InetAddress.getByName(MULTICAST_ADDRESS)

      // UDP gets lost; each search goes out twice
      repeat(SEND_COUNT) {
        searchTargets.forEach { target ->
          val message = mSearch(target, maxOf(1, minOf(MAX_MX, timeoutMs / 1000))).toByteArray(Charsets.US_ASCII)
          socket.send(DatagramPacket(message, message.size, group, PORT))
        }
      }

      val buffer = ByteArray(BUFFER_BYTES)
      while (true) {
        val remaining = deadline - System.currentTimeMillis()
        if (remaining <= 0) {
          break
        }

        socket.soTimeout = remaining.toInt()
        val packet = DatagramPacket(buffer, buffer.size)

        try {
          socket.receive(packet)
        } catch (e: SocketTimeoutException) {
          break
        }

        val reply = parse(String(packet.data, 0, packet.length, Charsets.UTF_8), packet.address.hostAddress ?: continue) ?: continue
        replies.putIfAbsent("${reply.usn}|${reply.st}|${reply.location}", reply)
      }
    }

    return replies.values.toList()
  }

  companion object {
    const val MULTICAST_ADDRESS = "239.255.255.250"
    const val PORT = 1900
    private const val SEND_COUNT = 2
    private const val MAX_MX = 3
    private const val BUFFER_BYTES = 8192

    fun mSearch(searchTarget: String, mx: Int): String =
      "M-SEARCH * HTTP/1.1\r\n" +
        "HOST: $MULTICAST_ADDRESS:$PORT\r\n" +
        "MAN: \"ssdp:discover\"\r\n" +
        "MX: $mx\r\n" +
        "ST: $searchTarget\r\n" +
        "\r\n"

    /** A reply's headers, case-insensitive. Null for anything that isn't a 200 reply with a LOCATION */
    fun parse(message: String, address: String): SsdpReply? {
      val lines = message.split("\r\n", "\n")
      if (lines.isEmpty() || !lines[0].startsWith("HTTP/1.1 200", ignoreCase = true)) {
        return null
      }

      val headers = lines.drop(1).mapNotNull { line ->
        val colon = line.indexOf(':')
        if (colon <= 0) null else line.substring(0, colon).trim().uppercase() to line.substring(colon + 1).trim()
      }.toMap()

      val location = headers["LOCATION"]?.takeIf { it.isNotEmpty() } ?: return null
      return SsdpReply(location, headers["ST"] ?: "", headers["USN"] ?: "", headers["SERVER"] ?: "", address)
    }
  }
}
