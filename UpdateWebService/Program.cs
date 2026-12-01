using Updater.Vertrag;
using UpdateWebService.Adapter;
using UpdateWebService.Kern.Anwendung;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddUpdateStorage(builder.Configuration);
builder.Services.AddSingleton<IUpdateService, UpdateService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
