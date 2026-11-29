using PreProcessorService;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5280, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
    });
});


builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<PreProcessorServiceImpl>();
app.MapGet("/", () => "Use um cliente gRPC para comunicar com o serviço.");

app.Run();
