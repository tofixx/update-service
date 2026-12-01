using System.Net.Sockets;

namespace Bootloader;

public static class Netzwerkfehler
{
    public static bool Ist(Exception fehler)
        => fehler is HttpRequestException or HttpIOException or TaskCanceledException
            or IOException { InnerException: SocketException };
}
