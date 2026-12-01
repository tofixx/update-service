using System.Text;
using Updater.Vertrag;

namespace BootloaderTests;

public class PruefsummeTests
{
    private const string Abc = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

    [Fact, Trait("Annahme", "A22")]
    public async Task Berechnet_SHA256_als_Hex_in_Kleinbuchstaben()
    {
        using var inhalt = new MemoryStream(Encoding.ASCII.GetBytes("abc"));

        Assert.Equal(Abc, await Pruefsumme.BerechneAsync(inhalt));
    }

    [Fact, Trait("Annahme", "A22")]
    public void Berechnet_fuer_Bytes_dasselbe_wie_fuer_einen_Stream()
        => Assert.Equal(Abc, Pruefsumme.Berechne(Encoding.ASCII.GetBytes("abc")));
}
