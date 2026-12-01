using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
                services.AddSingleton(abschnitt.GetSection("Dateisystem").Get<DateisystemOptionen>() ?? new DateisystemOptionen());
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
