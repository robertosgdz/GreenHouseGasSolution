using GreenHouseGas.McpServer.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Server;

// Versión "Muda" para WPF
// Se comunica por Stdio, osea habla directamente con los programas
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly();
var app = builder.Build();
DatabaseTools.ConfigureApi("https://localhost:7265");
await app.RunAsync();
