using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using GreenHouseGas.McpServer.Tools;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

// --- Clase auxiliar para el ruteo ---
public class ToolCall
{
    public string Name { get; set; } = "";
    public Dictionary<string, object?> Args { get; set; } = new();
}

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("[CLIENTE] Lanzando servidor MCP...");

        var serverProjectPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
            "GreenHouseGas.McpServer", "GreenHouseGas.McpServer.csproj"));

        var clientTransport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = "dotnet",
            Arguments = new[] { "run", "--project", serverProjectPath },
        });

        var client = await McpClient.CreateAsync(clientTransport);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("[CLIENTE] ✓ Servidor lanzado correctamente");
        Console.ResetColor();

        // Descubrir y listar herramientas disponibles
        Console.WriteLine("\n📋 Descubriendo herramientas disponibles...");
        var availableTools = new List<string>();
        try
        {
            var tools = await client.ListToolsAsync();
            if (tools.Any())
            {
                availableTools = tools.Select(t => t.Name).ToList();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✓ Herramientas registradas en el servidor:");
                foreach (var tool in tools)
                {
                    Console.WriteLine($"  • {tool.Name}: {tool.Description}");
                }
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("⚠️  No se encontraron herramientas en el servidor");
                Console.ResetColor();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"⚠️  Error al descubrir herramientas: {ex.Message}");
            Console.ResetColor();
        }

        Console.WriteLine("\n📋 Modos de operación:");
        Console.WriteLine("  🤖 MANUAL: Si escribes 'emisiones de X en Y' o 'pib de X en Y'");
        Console.WriteLine("  🧠 LLM: Si escribes algo más natural, se envía a OpenAI/LM Studio");
        Console.WriteLine("  📊 DEBUG: Escribe 'list_countries', 'list_series_names', etc");
        Console.WriteLine("  ❌ 'salir' - Termina el programa\n");

        string? input;
        while ((input = Console.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(input))
                continue;

            if (input.Equals("salir", StringComparison.OrdinalIgnoreCase))
                break;

            // --- ENRUTADOR DUAL: MANUAL primero, LLM después ---
            ToolCall? routed = null;
            string routerUsed = "";

            // 1. INTENTAR ENRUTADOR MANUAL
            routed = RouteToToolManual(input);
            if (routed != null)
            {
                routerUsed = "MANUAL (reglas detectadas)";
            }
            else
            {
                // 2. SI NO HAY REGLAS, USAR LLM
                Console.WriteLine("\n🧠 Enviando a LLM para procesamiento...");
                routed = await RouteToToolLLM(input, availableTools);
                if (routed != null)
                {
                    routerUsed = "LLM (procesamiento IA)";
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("❌ No se pudo procesar el comando. Intenta:");
                    Console.WriteLine("  • 'emisiones de <PAÍS> en <AÑO>'");
                    Console.WriteLine("  • 'pib de <PAÍS> en <AÑO>'");
                    Console.WriteLine("  • 'list_countries' (ver países disponibles)");
                    Console.ResetColor();
                    continue;
                }
            }

            Console.WriteLine($"\n[ROUTER={routerUsed}] Herramienta: {routed.Name}");
            Console.WriteLine($"[ROUTER] Parámetros: {JsonSerializer.Serialize(routed.Args)}");

            try
            {
                var result = await client.CallToolAsync(routed.Name, routed.Args);

                if (result?.Content != null && result.Content.Count > 0)
                {
                    var found = false;
                    foreach (var block in result.Content)
                    {
                        if (block is TextContentBlock textBlock)
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine($"\n✓ RESPUESTA:\n{textBlock.Text}\n");
                            Console.ResetColor();
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine($"\n⚠️  Respuesta sin contenido de texto\n");
                        Console.ResetColor();
                    }
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("\n⚠️  Sin respuesta del servidor\n");
                    Console.ResetColor();
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n❌ ERROR: {ex.Message}\n");
                Console.ResetColor();
            }
        }

        await client.DisposeAsync();
        Console.WriteLine("[CLIENTE] Desconectado.");
    }

    // ===== ENRUTADOR 1: MANUAL (Reglas) =====
    /// <summary>
    /// Enrutador manual con reglas específicas
    /// Detecta patrones como "emisiones de X en Y" y "pib de X en Y"
    /// </summary>
    static ToolCall? RouteToToolManual(string text)
    {
        text = text.Trim();
        var lowerText = text.ToLower();
        var parts = lowerText.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        // Patrón 1: "emisiones de PAÍS en AÑO"
        if (lowerText.Contains("emisiones") && lowerText.Contains(" de ") && lowerText.Contains(" en "))
        {
            var country = ExtractCountry(parts, "de");
            var year = ExtractYear(parts, "en");

            if (!string.IsNullOrEmpty(country) && year.HasValue)
            {
                return new ToolCall
                {
                    Name = "GetGreenhouseGasEmission",
                    Args = new Dictionary<string, object?>
                    {
                        { "country", country },
                        { "year", year.Value }
                    }
                };
            }
        }

        // Patrón 2: "pib de PAÍS en AÑO"
        if (lowerText.Contains("pib") && lowerText.Contains(" de ") && lowerText.Contains(" en "))
        {
            var country = ExtractCountry(parts, "de");
            var year = ExtractYear(parts, "en");

            if (!string.IsNullOrEmpty(country) && year.HasValue)
            {
                return new ToolCall
                {
                    Name = "GetGdpPerCapita",
                    Args = new Dictionary<string, object?>
                    {
                        { "country", country },
                        { "year", year.Value }
                    }
                };
            }
        }

        // Patrón 3: Cualquier comando directo (list_countries, list_series_names, etc)
        var directCommands = new[] { "list_", "listar", "mostrar" };
        if (directCommands.Any(cmd => lowerText.Contains(cmd)))
        {
            // Convertir a snake_case si es necesario
            var toolName = ConvertToSnakeCase(parts[0]);
            return new ToolCall
            {
                Name = toolName,
                Args = new Dictionary<string, object?>()
            };
        }

        return null;
    }

    // ===== ENRUTADOR 2: LLM (IA) =====
    /// <summary>
    /// Enrutador con LLM que procesa lenguaje natural
    /// Usa OpenAI compatible (LM Studio, ollama, etc)
    /// </summary>
    static async Task<ToolCall?> RouteToToolLLM(string userText, List<string> availableTools)
    {
        try
        {
            // Configuración del LLM
            var apiUrl = Environment.GetEnvironmentVariable("LLM_API_URL")
                ?? "http://127.0.0.1:1234/v1/chat/completions"; // LM Studio por defecto
            var model = Environment.GetEnvironmentVariable("LLM_MODEL")
                ?? "meta-llama-3.1-8b-instruct"; // Modelo por defecto
            var apiKey = Environment.GetEnvironmentVariable("LLM_API_KEY") ?? "";

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            if (!string.IsNullOrWhiteSpace(apiKey))
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            // System prompt que explica las herramientas disponibles
            var toolsList = string.Join("\n", availableTools.Select(t => $"  - {t}"));
            var systemPrompt = $@"Eres un asistente inteligente que convierte solicitudes en lenguaje natural a llamadas de herramientas MCP.

HERRAMIENTAS DISPONIBLES:
{toolsList}

INSTRUCCIONES:
1. Analiza la solicitud del usuario
2. Determina qué herramienta usar basándote en el significado
3. Extrae los parámetros necesarios
4. Devuelve EXCLUSIVAMENTE un JSON válido con este formato:
{{
  ""name"": ""NombreDeLaHerramienta"",
  ""arguments"": {{
    ""country"": ""nombre del país"",
    ""year"": número
  }}
}}

EJEMPLOS:
Usuario: ""¿Cuánto contaminó Argentina en 2019?""
Respuesta: {{""name"": ""GetGreenhouseGasEmission"", ""arguments"": {{""country"": ""Argentina"", ""year"": 2019}}}}

Usuario: ""Muéstrame el PIB per cápita de España en 2020""
Respuesta: {{""name"": ""GetGdpPerCapita"", ""arguments"": {{""country"": ""Spain"", ""year"": 2020}}}}

Usuario: ""dame los países""
Respuesta: {{""name"": ""ListCountries"", ""arguments"": {{}}}}

IMPORTANTE:
- Devuelve SOLO el JSON, sin explicaciones
- Los nombres de países deben ser en inglés
- El año debe ser un número entero";

            var body = new
            {
                model,
                temperature = 0.3,
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userText }
                }
            };

            var reqJson = JsonSerializer.Serialize(body, new JsonSerializerOptions { PropertyNamingPolicy = null });

            using var res = await http.PostAsync(apiUrl,
                new StringContent(reqJson, Encoding.UTF8, "application/json"));

            var txt = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"⚠️  LLM HTTP {(int)res.StatusCode}: {res.ReasonPhrase}");
                Console.ResetColor();
                return null;
            }

            using var doc = JsonDocument.Parse(txt);
            var choice = doc.RootElement.GetProperty("choices")[0].GetProperty("message");

            // Extraer el contenido de la respuesta
            if (choice.TryGetProperty("content", out var contentEl))
            {
                var content = contentEl.GetString();
                if (!string.IsNullOrWhiteSpace(content))
                {
                    // Intentar parsear como JSON directamente
                    if (TryParseToolCall(content, out var name, out var args))
                        return new ToolCall { Name = name!, Args = args! };

                    // Si falla, buscar JSON en el texto
                    var extracted = ExtractFirstJsonObject(content);
                    if (extracted is not null && TryParseToolCall(extracted, out var name2, out var args2))
                        return new ToolCall { Name = name2!, Args = args2! };
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"⚠️  Error en LLM: {ex.Message}");
            Console.ResetColor();
            return null;
        }
    }

    // ===== HELPERS =====

    /// <summary>
    /// Extrae el valor que viene después de una palabra clave
    /// Ej: "de argentina en 2020" con keyword "de" retorna "argentina"
    /// </summary>
    static string? ExtractCountry(string[] parts, string keyword)
    {
        var keywordIndex = Array.IndexOf(parts, keyword);
        if (keywordIndex >= 0 && keywordIndex + 1 < parts.Length)
        {
            return parts[keywordIndex + 1];
        }
        return null;
    }

    /// <summary>
    /// Extrae el año que viene después de una palabra clave
    /// Ej: "en 2020" con keyword "en" retorna 2020
    /// </summary>
    static int? ExtractYear(string[] parts, string keyword)
    {
        var keywordIndex = Array.IndexOf(parts, keyword);
        if (keywordIndex >= 0 && keywordIndex + 1 < parts.Length)
        {
            if (int.TryParse(parts[keywordIndex + 1], out var year))
            {
                return year;
            }
        }
        return null;
    }

    /// <summary>
    /// Convierte PascalCase a snake_case
    /// Ej: "ListCountries" -> "list_countries"
    /// </summary>
    static string ConvertToSnakeCase(string text)
    {
        var result = "";
        foreach (char c in text)
        {
            if (char.IsUpper(c) && result.Length > 0)
                result += "_";
            result += char.ToLower(c);
        }
        return result;
    }

    /// <summary>
    /// Parsea un JSON para extraer nombre de herramienta y argumentos
    /// </summary>
    static bool TryParseToolCall(string json, out string? name, out Dictionary<string, object?>? args)
    {
        name = null;
        args = null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            name = root.TryGetProperty("name", out var n) ? n.GetString() : null;
            args = root.TryGetProperty("arguments", out var a) && a.ValueKind == JsonValueKind.Object
                ? JsonSerializer.Deserialize<Dictionary<string, object?>>(a.GetRawText())
                : new Dictionary<string, object?>();

            return !string.IsNullOrWhiteSpace(name);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Extrae el primer objeto JSON encontrado en un texto
    /// Soporta texto alrededor del JSON
    /// </summary>
    static string? ExtractFirstJsonObject(string s)
    {
        var startIdx = s.IndexOf('{');
        var endIdx = s.LastIndexOf('}');

        if (startIdx >= 0 && endIdx > startIdx)
        {
            return s.Substring(startIdx, endIdx - startIdx + 1);
        }

        return null;
    }
}
