using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Servidor MCP por stdio: el cliente lo lanza y le habla por la entrada y la salida estándar.
var builder = Host.CreateApplicationBuilder(args);

// Toda la información de diagnóstico va a la salida de errores para no mezclarse con el protocolo
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly();

await builder.Build().RunAsync();
