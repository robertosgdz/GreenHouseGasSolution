using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace GreenHouseGas.ChatMcp
{
    // Datos para que el servidor MCP pueda entrar en la API con el mismo usuario que el cliente
    public sealed record OpcionesChat(string ApiUrl, string Usuario, string Clave);

    // Cliente MCP: lanza el servidor, decide la herramienta (primero reglas, después IA) y la ejecuta
    public sealed class ClienteChatMcp : IAsyncDisposable
    {
        private readonly OpcionesChat _opciones;
        private readonly EnrutadorLlm _llm = new();
        private McpClient? _cliente;

        public event Action<string>? Registro;

        public ClienteChatMcp(OpcionesChat opciones)
        {
            _opciones = opciones;
            _llm.Registro += m => Registro?.Invoke(m);
        }

        public bool Conectado => _cliente != null;
        public IReadOnlyList<string> HerramientasDisponibles { get; private set; } = Array.Empty<string>();

        public async Task IniciarAsync(CancellationToken ct = default)
        {
            if (_cliente != null) return;

            var proyecto = BuscarProyectoServidor();
            Registro?.Invoke("Iniciando el servidor MCP...");

            var transporte = new StdioClientTransport(new StdioClientTransportOptions
            {
                Name = "GreenHouseGas",
                Command = "dotnet",
                Arguments = new[] { "run", "--project", proyecto, "--no-launch-profile" },
                // El usuario llega al servidor por variables de entorno, nunca escrito en el código
                EnvironmentVariables = new Dictionary<string, string?>
                {
                    ["GHG_API_URL"] = _opciones.ApiUrl,
                    ["GHG_USUARIO"] = _opciones.Usuario,
                    ["GHG_CLAVE"] = _opciones.Clave,
                    ["DOTNET_NOLOGO"] = "1"
                }
            });

            _cliente = await McpClient.CreateAsync(transporte, cancellationToken: ct);
            var herramientas = await _cliente.ListToolsAsync(cancellationToken: ct);
            HerramientasDisponibles = herramientas.Select(h => h.Name).ToList();
            Registro?.Invoke($"Servidor MCP conectado: {HerramientasDisponibles.Count} herramientas.");
        }

        public async Task<RespuestaChat> PreguntarAsync(string pregunta, CancellationToken ct = default)
        {
            if (_cliente == null)
                return new RespuestaChat("El servidor MCP no está conectado.");

            // 1. Enrutador de reglas; 2. si no reconoce la pregunta, enrutador con IA
            var llamada = EnrutadorReglas.Enrutar(pregunta);
            var enrutador = "reglas";
            if (llamada == null)
            {
                enrutador = "IA";
                Registro?.Invoke("Las reglas no la reconocen: se consulta a la IA.");
                llamada = await _llm.EnrutarAsync(pregunta, ct);
            }

            if (llamada == null)
                return new RespuestaChat(
                    "No he entendido la pregunta. Solo tengo datos de países africanos entre 2018 y 2023. Prueba, por ejemplo: «emisiones de Kenia en 2020» o «lista de países».",
                    enrutador);

            Registro?.Invoke($"Enrutador {enrutador}: {llamada.Nombre}");
            var resultado = await _cliente.CallToolAsync(llamada.Nombre, llamada.Argumentos, cancellationToken: ct);
            var texto = string.Join("\n", resultado.Content.OfType<TextContentBlock>().Select(b => b.Text)).Trim();

            return new RespuestaChat(texto.Length > 0 ? texto : "(El servidor no ha devuelto respuesta)", enrutador, llamada.Nombre);
        }

        public async ValueTask DisposeAsync()
        {
            if (_cliente != null)
            {
                await _cliente.DisposeAsync();
                _cliente = null;
            }
        }

        // Busca el proyecto del servidor subiendo desde la carpeta del programa.
        // Se puede indicar otro con la variable GHG_MCP_SERVIDOR.
        private static string BuscarProyectoServidor()
        {
            var indicado = Environment.GetEnvironmentVariable("GHG_MCP_SERVIDOR");
            if (!string.IsNullOrEmpty(indicado) && File.Exists(indicado))
                return indicado;

            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var ruta = Path.Combine(dir.FullName, "GreenHouseGas.McpServer", "GreenHouseGas.McpServer.csproj");
                if (File.Exists(ruta)) return ruta;
            }

            throw new FileNotFoundException("No se encuentra el proyecto GreenHouseGas.McpServer. Indica su ruta en GHG_MCP_SERVIDOR.");
        }
    }
}
