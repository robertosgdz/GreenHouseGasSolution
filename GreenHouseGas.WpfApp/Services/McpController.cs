using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GreenHouseGas.WPF.Services
{
    public class McpController
    {
        private McpClient? _client;
        private List<string> _availableTools = new();
        private bool _isInitialized = false;

        // Eventos para comunicarnos con la Vista
        public event EventHandler<string>? OnLog;
        public event EventHandler<string>? OnError;
        public event EventHandler<string>? OnResponse;

        public async Task InitializeAsync()
        {
            try
            {
                Log("Inicializando servidor MCP...");

                var currentDir = AppContext.BaseDirectory;
                // Ruta relativa al proyecto del servidor
                var serverProjectPath = Path.GetFullPath(
                    Path.Combine(currentDir, "..", "..", "..", "..",
                    "GreenHouseGas.McpServer", "GreenHouseGas.McpServer.csproj"));

                if (!File.Exists(serverProjectPath))
                {
                    throw new FileNotFoundException($"ERROR CRÍTICO: No encuentro el proyecto del servidor en:\n{serverProjectPath}");
                }

                // Configuración del transporte STDIO
                var clientTransport = new StdioClientTransport(new StdioClientTransportOptions
                {
                    Command = "dotnet",
                    Arguments = new[] { "run", "--project", serverProjectPath, "--stdio" },
                });

                Log("Lanzando proceso 'dotnet run'...");
                _client = await McpClient.CreateAsync(clientTransport);

                var tools = await _client.ListToolsAsync();
                _availableTools = tools.Select(t => t.Name).ToList();

                Log($"✓ MCP Conectado. {_availableTools.Count} herramientas disponibles.");
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                Error($"Fallo de conexión MCP: {ex.Message}");
                throw;
            }
        }

        public async Task<string> ProcessQueryAsync(string userInput)
        {
            if (!_isInitialized || _client == null)
            {
                Error("El servidor MCP no está iniciado.");
                return "Error: MCP desconectado.";
            }

            try
            {
                ToolCall? toolCall = null;

                // ---------------------------------------------------------
                // 🚦 FASE 1: ENRUTADOR MANUAL (Reglas / Regex)
                // ---------------------------------------------------------
                toolCall = RouteToToolManual(userInput);

                if (toolCall != null)
                {
                    Log("⚡ [Router] Regla Manual detectada. Ejecutando...");
                }
                // ---------------------------------------------------------
                // 🧠 FASE 2: ENRUTADOR IA (Inteligencia Artificial)
                // ---------------------------------------------------------
                else
                {
                    Log("🤖 [Router] Frase compleja. Consultando a IA...");
                    toolCall = await RouteToToolLLM(userInput);
                }

                if (toolCall == null)
                {
                    return "Lo siento, no entendí qué herramienta usar para esa consulta.";
                }

                // ---------------------------------------------------------
                // 🚀 FASE 3: EJECUCIÓN (Llamada al Servidor)
                // ---------------------------------------------------------
                Log($"Ejecutando herramienta: {toolCall.Name}...");

                var result = await _client.CallToolAsync(toolCall.Name, toolCall.Args);

                var respuestaTexto = "";
                if (result?.Content != null)
                {
                    foreach (var block in result.Content)
                    {
                        if (block is TextContentBlock textBlock)
                        {
                            respuestaTexto += textBlock.Text + "\n";
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(respuestaTexto)) respuestaTexto = "(Sin respuesta)";
                OnResponse?.Invoke(this, respuestaTexto);
                return respuestaTexto;
            }
            catch (Exception ex)
            {
                Error($"Error al procesar: {ex.Message}");
                return $"Error: {ex.Message}";
            }
        }

        public async Task ShutdownAsync()
        {
            try
            {
                if (_client != null)
                {
                    await _client.DisposeAsync();
                    _client = null;
                    _isInitialized = false;
                }
            }
            catch (Exception ex)
            {
                Error($"Error al cerrar sesión: {ex.Message}");
            }
        }

        // =================================================================================
        // 1. LÓGICA MANUAL (REGEX + DICCIONARIO RÁPIDO)
        // =================================================================================
        private ToolCall? RouteToToolManual(string text)
        {
            try
            {
                text = text.Trim();

                // 1. LISTAR PAÍSES
                if (Regex.IsMatch(text, @"(listar|ver|dame|mostrar).*(lista|paises|countries)", RegexOptions.IgnoreCase))
                {
                    return new ToolCall { Name = "ListAllCountries", Args = new Dictionary<string, object?>() };
                }

                // 2. EMISIONES
                if (Regex.IsMatch(text, @"(dame|quiero|ver|list|mostrar).*(emision|gases|greenhouse)", RegexOptions.IgnoreCase) &&
                    Regex.IsMatch(text, @"\d{4}"))
                {
                    var yearStr = Regex.Match(text, @"\d{4}").Value;
                    int year = int.Parse(yearStr);
                    string? country = ExtractCountrySimple(text);
                    if (country == null) return null; // Fallback a IA

                    return new ToolCall { Name = "GetGreenhouseGasEmission", Args = new Dictionary<string, object?> { { "country", country }, { "year", year } } };
                }

                // 3. PIB PER CÁPITA
                if (Regex.IsMatch(text, @"(dame|quiero|ver|list|mostrar).*(pib|gdp|riqueza)", RegexOptions.IgnoreCase) &&
                    Regex.IsMatch(text, @"\d{4}"))
                {
                    var yearStr = Regex.Match(text, @"\d{4}").Value;
                    int year = int.Parse(yearStr);
                    string? country = ExtractCountrySimple(text);
                    if (country == null) return null;

                    return new ToolCall { Name = "GetGdpPerCapita", Args = new Dictionary<string, object?> { { "country", country }, { "year", year } } };
                }

                // 4. GOBIERNO (Efectividad)
                if (Regex.IsMatch(text, @"(gobierno|government|efectividad|effectiveness)", RegexOptions.IgnoreCase) &&
                    Regex.IsMatch(text, @"\d{4}"))
                {
                    var yearStr = Regex.Match(text, @"\d{4}").Value;
                    int year = int.Parse(yearStr);
                    string? country = ExtractCountrySimple(text);
                    if (country == null) return null;

                    return new ToolCall { Name = "GetGovernmentEffectiveness", Args = new Dictionary<string, object?> { { "country", country }, { "year", year } } };
                }

                // 5. CPIA (Calidad Admin)
                if (Regex.IsMatch(text, @"(cpia|administracion|administration|calidad|quality|rating|nota)", RegexOptions.IgnoreCase) &&
                    Regex.IsMatch(text, @"\d{4}"))
                {
                    var yearStr = Regex.Match(text, @"\d{4}").Value;
                    int year = int.Parse(yearStr);
                    string? country = ExtractCountrySimple(text);
                    if (country == null) return null;

                    return new ToolCall { Name = "GetCpiaRating", Args = new Dictionary<string, object?> { { "country", country }, { "year", year } } };
                }

                return null;
            }
            catch { return null; }
        }

        // =================================================================================
        // 2. LÓGICA IA (PROMPT ACTUALIZADO CON TUS 5 HERRAMIENTAS)
        // =================================================================================
        private async Task<ToolCall?> RouteToToolLLM(string userText)
        {
            try
            {
                var apiUrl = "http://127.0.0.1:1234/v1/chat/completions";
                var model = "meta-llama-3.1-8b-instruct";

                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

                // ESTE PROMPT ES CLAVE: Enseña a la IA las herramientas y los nombres raros
                var systemPrompt = @"
Eres un motor de traducción JSON estricto. NO inventes texto.
Convierte preguntas en llamadas a herramientas.

HERRAMIENTAS:
- GetGreenhouseGasEmission(country, year)
- GetGdpPerCapita(country, year)
- GetGovernmentEffectiveness(country, year)
- GetCpiaRating(country, year)
- ListAllCountries()

REGLAS OBLIGATORIAS DE PAÍSES:
- Si el usuario dice 'Kenya', el country debe ser EXACTAMENTE: ""Kenya""
- Si dice 'Congo', usa: ""Congo, Rep.""
- Si dice 'RDC', usa: ""Congo, Dem. Rep.""
- Si dice 'Gambia', usa: ""Gambia, The""
- Si dice 'Egipto', usa: ""Egypt, Arab Rep.""

INSTRUCCIONES DE LIMPIEZA:
- Extrae SOLO el nombre del país. Elimina preposiciones ('de', 'para', 'en').
- Ejemplo MAL: ""country"": ""Kenya Para""
- Ejemplo BIEN: ""country"": ""Kenya""

Responde SOLO JSON válido:
{ ""name"": ""GetCpiaRating"", ""arguments"": { ""country"": ""Kenya"", ""year"": 2019 } }
";


                var body = new
                {
                    model = model,
                    temperature = 0.1,
                    messages = new object[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = $"Pregunta: {userText}" }
                    },
                    stream = false
                };

                var reqJson = JsonSerializer.Serialize(body);
                var content = new StringContent(reqJson, Encoding.UTF8, "application/json");

                var res = await http.PostAsync(apiUrl, content);
                if (!res.IsSuccessStatusCode) return null;

                var txt = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(txt);
                var jsonContent = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();

                var cleanJson = ExtractFirstJsonObject(jsonContent ?? "");
                if (cleanJson != null && TryParseToolCall(cleanJson, out var name, out var args))
                {
                    Log($"🧠 IA decidió usar: {name} (Args: {JsonSerializer.Serialize(args)})");
                    return new ToolCall { Name = name!, Args = args! };
                }
                return null;
            }
            catch (Exception ex)
            {
                Error($"Fallo en LM Studio: {ex.Message}");
                return null;
            }
        }

        // =================================================================================
        // 3. LIMPIEZA Y DICCIONARIO MANUAL
        // =================================================================================
        private string? ExtractCountrySimple(string text)
        {
            // DICCIONARIO MAESTRO: Alias + Países Estándar que quieras detectar manualmente
            // La clave es lo que buscas en el texto, el valor es el nombre oficial en BD.
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // --- CONFLICTIVOS / TRADUCCIONES ---
        { "gambia", "Gambia, The" },
        { "egipto", "Egypt, Arab Rep." },
        { "egypt", "Egypt, Arab Rep." },
        { "congo", "Congo, Rep." },
        { "rdc", "Congo, Dem. Rep." },
        { "republica democratica del congo", "Congo, Dem. Rep." },
        { "costa de marfil", "Cote d'Ivoire" },
        { "cote d'ivoire", "Cote d'Ivoire" },
        { "sao tome", "Sao Tome and Principe" },
        { "guinea bissau", "Guinea-Bissau" },
        { "sudafrica", "South Africa" },
        { "republica centroafricana", "Central African Republic" },
        { "guinea ecuatorial", "Equatorial Guinea" },
        { "cabo verde", "Cabo Verde" },
        { "marruecos", "Morocco" },
        { "etiopia", "Ethiopia" },
        { "kenia", "Kenya" },
        { "argelia", "Algeria" },
        { "ruanda", "Rwanda" },
        { "zimbabue", "Zimbabwe" },
        { "suazilandia", "Eswatini" },

        // --- PAÍSES SIMPLES (Para detectarlos entre el ruido) ---
        // Añade aquí los que quieras que funcionen con el manual
        { "zambia", "Zambia" },
        { "kenya", "Kenya" },
        { "angola", "Angola" },
        { "benin", "Benin" },
        { "botswana", "Botswana" },
        { "burkina faso", "Burkina Faso" },
        { "burundi", "Burundi" },
        { "cameroon", "Cameroon" },
        { "chad", "Chad" },
        { "comoros", "Comoros" },
        { "djibouti", "Djibouti" },
        { "eritrea", "Eritrea" },
        { "gabon", "Gabon" },
        { "ghana", "Ghana" },
        { "guinea", "Guinea" },
        { "lesotho", "Lesotho" },
        { "liberia", "Liberia" },
        { "libya", "Libya" },
        { "madagascar", "Madagascar" },
        { "malawi", "Malawi" },
        { "mali", "Mali" },
        { "mauritania", "Mauritania" },
        { "mauritius", "Mauritius" },
        { "mozambique", "Mozambique" },
        { "namibia", "Namibia" },
        { "niger", "Niger" },
        { "nigeria", "Nigeria" },
        { "senegal", "Senegal" },
        { "seychelles", "Seychelles" },
        { "sierra leone", "Sierra Leone" },
        { "somalia", "Somalia" },
        { "south sudan", "South Sudan" },
        { "sudan", "Sudan" },
        { "tanzania", "Tanzania" },
        { "togo", "Togo" },
        { "tunisia", "Tunisia" },
        { "uganda", "Uganda" },
        { "zimbabwe", "Zimbabwe" }
    };

            // 1. ESTRATEGIA INTELIGENTE: ¿Contiene el texto alguna clave del mapa?
            // Ordenamos por longitud para que "South Sudan" gane a "Sudan".
            var foundKey = map.Keys
                .OrderByDescending(k => k.Length)
                .FirstOrDefault(k => text.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);

            if (foundKey != null)
            {
                return map[foundKey];
            }

            // 2. FALLBACK (LIMPIEZA): Por si es un país que se nos olvidó poner en la lista
            var clean = Regex.Replace(text, @"\b(ahora|pues|bueno|dame|quiero|ver|list|mostrar|las|los|el|la|emision|emisiones|pib|gdp|gobierno|government|efectividad|effectiveness|cpia|administracion|admin|calidad|nota|rating|de|del|en|para|por|\d{4})\b", "", RegexOptions.IgnoreCase).Trim();
            clean = Regex.Replace(clean, @"\s+", " ");

            if (string.IsNullOrWhiteSpace(clean) || clean.Length < 3) return null;

            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(clean.ToLower());
        }


        private bool TryParseToolCall(string json, out string? name, out Dictionary<string, object?>? args)
        {
            name = null; args = null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("name", out var n)) name = n.GetString();
                if (doc.RootElement.TryGetProperty("arguments", out var a))
                    args = JsonSerializer.Deserialize<Dictionary<string, object?>>(a.GetRawText());
                return !string.IsNullOrEmpty(name);
            }
            catch { return false; }
        }

        private string? ExtractFirstJsonObject(string s)
        {
            var start = s.IndexOf('{');
            var end = s.LastIndexOf('}');
            return (start >= 0 && end > start) ? s.Substring(start, end - start + 1) : null;
        }

        private void Log(string message) => OnLog?.Invoke(this, message);
        private void Error(string message) => OnError?.Invoke(this, message);
    }

    public class ToolCall
    {
        public string Name { get; set; } = "";
        public Dictionary<string, object?> Args { get; set; } = new();
    }
}
