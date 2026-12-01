using System.Net.Http;
using System.Net.Sockets;
using Bootloader;

namespace BootloaderTests;

public class NetzwerkfehlerTests
{
    public static TheoryData<Exception> Netzwerkfehler => new()
    {
        new HttpRequestException("Verbindung verweigert"),
        new HttpIOException(HttpRequestError.ResponseEnded, "Verbindung während des Downloads abgebrochen"),
        new IOException("Unable to read data from the transport connection", new SocketException(10054)),
        new TaskCanceledException("Zeitüberschreitung")
    };

    public static TheoryData<Exception> AndereFehler => new()
    {
        new IOException("Datei gesperrt"),
        new UnauthorizedAccessException("Zugriff verweigert")
    };

    [Theory, Trait("Issue", "I7")]
    [MemberData(nameof(Netzwerkfehler))]
    public void Erkennt_Netzwerkfehler_auch_wenn_sie_IOException_sind(Exception fehler)
        => Assert.True(Bootloader.Netzwerkfehler.Ist(fehler));

    [Theory, Trait("Issue", "I7")]
    [MemberData(nameof(AndereFehler))]
    public void Haelt_lokale_Dateifehler_nicht_fuer_Netzwerkfehler(Exception fehler)
        => Assert.False(Bootloader.Netzwerkfehler.Ist(fehler));
}
