using GreenHouseGas.ChatMcp;
using System.Text;

// Cliente MCP de consola: lanza el servidor MCP y responde preguntas en lenguaje natural.
// Primero prueba el enrutador de reglas y, si no reconoce la pregunta, el de IA.
Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var apiUrl = Environment.GetEnvironmentVariable("GHG_API_URL") ?? "https://localhost:7265";
Console.WriteLine($"Cliente MCP - API en {apiUrl}");
Console.Write("Usuario: ");
var usuario = Console.ReadLine() ?? "";
Console.Write("Contraseña: ");
var clave = LeerOculto();

await using var chat = new ClienteChatMcp(new OpcionesChat(apiUrl, usuario, clave));
chat.Registro += m => Escribir($"   {m}", ConsoleColor.DarkGray);

try
{
    await chat.IniciarAsync();
}
catch (Exception ex)
{
    Escribir($"No se pudo iniciar el servidor MCP: {ex.Message}", ConsoleColor.Red);
    return 1;
}

Escribir($"Herramientas: {string.Join(", ", chat.HerramientasDisponibles)}", ConsoleColor.Cyan);
Console.WriteLine("Ejemplos: «emisiones de Kenia en 2020», «lista de países», «¿cómo de eficaz era el gobierno de Ghana en 2021?»");
Console.WriteLine("Escribe 'salir' para terminar.");

while (true)
{
    Escribir("\nPregunta > ", ConsoleColor.Yellow, salto: false);
    var pregunta = Console.ReadLine();
    if (pregunta == null || pregunta.Trim().Equals("salir", StringComparison.OrdinalIgnoreCase)) break;
    if (string.IsNullOrWhiteSpace(pregunta)) continue;

    try
    {
        var respuesta = await chat.PreguntarAsync(pregunta);
        if (respuesta.Herramienta != null)
            Escribir($"   [enrutador: {respuesta.Enrutador} -> {respuesta.Herramienta}]", ConsoleColor.DarkGray);
        Escribir(respuesta.Texto, ConsoleColor.Green);
    }
    catch (Exception ex)
    {
        Escribir($"Error: {ex.Message}", ConsoleColor.Red);
    }
}
return 0;

static void Escribir(string texto, ConsoleColor color, bool salto = true)
{
    Console.ForegroundColor = color;
    if (salto) Console.WriteLine(texto); else Console.Write(texto);
    Console.ResetColor();
}

// Lee la contraseña sin mostrarla en pantalla
static string LeerOculto()
{
    if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
    var clave = new StringBuilder();
    while (true)
    {
        var tecla = Console.ReadKey(intercept: true);
        if (tecla.Key == ConsoleKey.Enter) break;
        if (tecla.Key == ConsoleKey.Backspace) { if (clave.Length > 0) { clave.Length--; Console.Write("\b \b"); } }
        else if (!char.IsControl(tecla.KeyChar)) { clave.Append(tecla.KeyChar); Console.Write('*'); }
    }
    Console.WriteLine();
    return clave.ToString();
}
