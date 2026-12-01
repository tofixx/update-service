using NetArchTest.Rules;
using Bootloader;

namespace BootloaderTests;

public class ArchitekturTests
{
    [Fact]
    public void Bootloader_kennt_keinen_Server_Code()
    {
        var ergebnis = Types.InAssembly(typeof(Updateentscheidung).Assembly)
            .ShouldNot().HaveDependencyOnAny("UpdateWebService", "Microsoft.AspNetCore")
            .GetResult();

        Assert.True(ergebnis.IsSuccessful, "Regel verletzt von: " + string.Join(", ", ergebnis.FailingTypeNames ?? []));
    }

    [Fact]
    public void Entscheidung_kennt_weder_HTTP_noch_Dateisystem()
    {
        var ergebnis = Types.InAssembly(typeof(Updateentscheidung).Assembly)
            .That().HaveName(nameof(Updateentscheidung))
            .ShouldNot().HaveDependencyOnAny("System.Net.Http", "System.IO", "Updater.Client")
            .GetResult();

        Assert.True(ergebnis.IsSuccessful, "Regel verletzt von: " + string.Join(", ", ergebnis.FailingTypeNames ?? []));
    }
}
