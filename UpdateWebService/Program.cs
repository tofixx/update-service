using Updater.Vertrag;
using UpdateWebService.Adapter;
using UpdateWebService.Fehler;
using UpdateWebService.Kern.Anwendung;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddUpdateStorage(builder.Configuration)
    .AddSingleton<UpdateService>()
    .AddSingleton<IUpdateService>(dienste => dienste.GetRequiredService<UpdateService>())
    .AddSingleton<IUpdateVerwaltung>(dienste => dienste.GetRequiredService<UpdateService>())
    .AddFehlerbehandlung()
    .AddOpenApi()
    .AddControllers();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
