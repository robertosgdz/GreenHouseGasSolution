using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace GreenHouseGas.ChatMcp
{
    // Enrutador con IA: se usa cuando las reglas no reconocen la pregunta.
    // Habla con cualquier servidor compatible con la API de OpenAI (LM Studio por defecto).
    public sealed class EnrutadorLlm
    {
        // Se pueden cambiar con variables de entorno, sin tocar el código
        private readonly string _url = Environment.GetEnvironmentVariable("LLM_API_URL") ?? "http://127.0.0.1:1234/v1";
        private readonly string? _modelo = Environment.GetEnvironmentVariable("LLM_MODEL");
        private readonly string? _clave = Environment.GetEnvironmentVariable("LLM_API_KEY");
        private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(3) }; // la primera pregunta puede tardar mientras se carga el modelo

        public event Action<string>? Registro;

        private const string Instrucciones = """
            Eres un traductor de preguntas a llamadas de herramientas. Responde SOLO con un objeto JSON, sin texto alrededor.

            Herramientas:
            - GetGreenhouseGasEmission(country, year): emisiones de gases de efecto invernadero
            - GetGdpPerCapita(country, year): PIB per cápita
            - GetGovernmentEffectiveness(country, year): eficacia del gobierno
            - GetCpiaRating(country, year): nota CPIA de la administración pública
            - ListAllCountries(): lista de países disponibles

            El país va en inglés, con el nombre del Banco Mundial. Casos especiales:
            Congo -> "Congo, Rep."; República Democrática del Congo -> "Congo, Dem. Rep.";
            Gambia -> "Gambia, The"; Egipto -> "Egypt, Arab Rep."; Costa de Marfil -> "Cote d'Ivoire".
            Escribe solo el nombre del país, sin preposiciones. El año es un número.

            Ejemplo: {"name": "GetCpiaRating", "arguments": {"country": "Kenya", "year": 2019}}
            Si la pregunta no encaja con ninguna herramienta, responde: {"name": "none"}
            """;

        public async Task<LlamadaHerramienta?> EnrutarAsync(string pregunta, CancellationToken ct = default)
        {
            try
            {
                if (!string.IsNullOrEmpty(_clave))
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _clave);

                var modelo = _modelo ?? await PrimerModeloAsync(ct);
                if (modelo == null)
                {
                    Registro?.Invoke("La IA no tiene ningún modelo cargado.");
                    return null;
                }

                var peticion = new
                {
                    model = modelo,
                    temperature = 0.1,
                    stream = false,
                    messages = new object[]
                    {
                        new { role = "system", content = Instrucciones },
                        new { role = "user", content = pregunta }
                    }
                };

                using var respuesta = await _http.PostAsJsonAsync($"{_url.TrimEnd('/')}/chat/completions", peticion, ct);
                if (!respuesta.IsSuccessStatusCode)
                {
                    Registro?.Invoke($"La IA ha respondido con un error ({(int)respuesta.StatusCode}).");
                    return null;
                }

                using var doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));
                var texto = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                return Interpretar(texto ?? "");
            }
            catch (HttpRequestException)
            {
                Registro?.Invoke($"No se puede conectar con la IA en {_url}. ¿Está encendido LM Studio (u Ollama)?");
                return null;
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                Registro?.Invoke("La IA ha tardado demasiado en responder.");
                return null;
            }
        }

        // Convierte la respuesta del modelo en una llamada válida, o null si no lo es
        public static LlamadaHerramienta? Interpretar(string texto)
        {
            int inicio = texto.IndexOf('{'), fin = texto.LastIndexOf('}');
            if (inicio < 0 || fin <= inicio) return null;

            try
            {
                using var doc = JsonDocument.Parse(texto[inicio..(fin + 1)]);
                var raiz = doc.RootElement;
                var nombre = raiz.TryGetProperty("name", out var n) ? n.GetString() : null;
                if (nombre == null || !Herramientas.Todas.Contains(nombre)) return null;
                if (nombre == Herramientas.Paises) return LlamadaHerramienta.Crear(nombre);

                if (!raiz.TryGetProperty("arguments", out var args)) return null;
                var pais = args.TryGetProperty("country", out var c) ? c.GetString()?.Trim() : null;
                int? anio = args.TryGetProperty("year", out var y)
                    ? y.ValueKind == JsonValueKind.Number ? y.GetInt32()
                    : int.TryParse(y.GetString(), out var a) ? a : null
                    : null;

                if (string.IsNullOrEmpty(pais) || anio == null) return null;

                // El país tiene que ser uno del dataset: así no se consulta un país que el modelo se ha inventado
                var paisDataset = EnrutadorReglas.NombreEnDataset(pais);
                return paisDataset == null ? null : LlamadaHerramienta.Crear(nombre, paisDataset, anio);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
            {
                return null;
            }
        }

        private async Task<string?> PrimerModeloAsync(CancellationToken ct)
        {
            using var doc = JsonDocument.Parse(await _http.GetStringAsync($"{_url.TrimEnd('/')}/models", ct));
            return doc.RootElement.GetProperty("data").EnumerateArray()
                .Select(m => m.GetProperty("id").GetString())
                .FirstOrDefault(id => id != null && !id.Contains("embed", StringComparison.OrdinalIgnoreCase));
        }
    }
}
