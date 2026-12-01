using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UpdateWebService.Adapter.Datenbank;
using UpdateWebService.Adapter.Dateisystem;
using UpdateWebService.Kern.Anwendung;

namespace UpdateWebService.Adapter;

public static class StorageRegistrierung
{
    public static IServiceCollection AddUpdateStorage(this IServiceCollection services, IConfiguration konfiguration)
    {
        var abschnitt = konfiguration.GetSection("UpdateStorage");
        switch (abschnitt["Provider"])
        {
            case "Filesystem":
                services.AddOptions<DateisystemOptionen>().Bind(abschnitt.GetSection("Dateisystem")).ValidateOnStart();
                services.AddSingleton<IValidateOptions<DateisystemOptionen>, DateisystemOptionenPruefung>();
                services.AddSingleton(dienste => dienste.GetRequiredService<IOptions<DateisystemOptionen>>().Value);
                services.AddSingleton<FilesystemUpdateStorage>();
                services.AddSingleton<IUpdateStorage>(dienste => dienste.GetRequiredService<FilesystemUpdateStorage>());
                services.AddHostedService<DateisystemBeimStartEinlesen>();
                break;
            case "Database":
                services.AddSingleton<IUpdateStorage, DatabaseUpdateStorage>();
                break;
            default:
                throw new InvalidOperationException(
                    $"Unbekannter Speicher '{abschnitt["Provider"]}' in UpdateStorage:Provider. Erlaubt: Filesystem, Database.");
        }

        return services;
    }
}
