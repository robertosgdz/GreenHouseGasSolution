using GreenHouseGas.Core.Models;
using ModelContextProtocol.Server;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace GreenHouseGas.McpServer.Tools
{
    [McpServerToolType]
    public static class DatabaseTools
    {
        // Cliente HTTP que ignora SSL para desarrollo local, como es en localhost con certificado autofirmado lo ve como no seguro
        private static HttpClient _httpClient = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true
        });

        private static string _apiUrl = "https://localhost:7265";
        private static string _authToken = "";

        // Credenciales del Bot para autenticarse en la API
        private const string BOT_USER = "admin";
        private const string BOT_PASS = "1234";

        public static void ConfigureApi(string apiUrl)
        {
            _apiUrl = apiUrl;
            Console.WriteLine($"[DatabaseTools] ✓ API URL configurada: {_apiUrl}");
        }

        private static async Task AuthenticateAsync()
        {
            if (!string.IsNullOrEmpty(_authToken)) return;

            Console.WriteLine("[MCP Auth] Iniciando sesión como bot...");

            try
            {
                var loginData = new { Username = BOT_USER, Password = BOT_PASS };
                var response = await _httpClient.PostAsJsonAsync($"{_apiUrl}/api/Auth/login", loginData);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<LoginResult>();
                    _authToken = result?.Token ?? "";

                    if (!string.IsNullOrEmpty(_authToken))
                    {
                        _httpClient.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", _authToken);
                        Console.WriteLine("[MCP Auth] ✓ Login exitoso.");
                    }
                }
                else
                {
                    Console.WriteLine($"[MCP Auth] ✗ Fallo login: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MCP Auth] Error conexión: {ex.Message}");
            }
        }

        private static async Task<List<GreenHouseGasEmission>> FetchDataFromApiAsync()
        {
            try
            {
                await AuthenticateAsync();

                if (string.IsNullOrEmpty(_authToken))
                    throw new Exception("No se pudo autenticar con la API.");

                var response = await _httpClient.GetFromJsonAsync<List<GreenHouseGasEmission>>($"{_apiUrl}/api/emissions");
                return response ?? new List<GreenHouseGasEmission>();
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"[Error API] {ex.Message}");
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    _authToken = ""; // Invalidar token para reintentar
                }
                throw;
            }
        }

        // =========================================================
        // HERRAMIENTA 1: EMISIONES
        // =========================================================
        [McpServerTool(Name = "GetGreenhouseGasEmission")]
        [Description("Obtiene las emisiones totales de gases de efecto invernadero (kt)")]
        public static async Task<string> GetGreenhouseGasEmission(string country, int year)
        {
            Console.WriteLine($"[MCP Tool] Emisiones -> {country}, {year}");
            // Usamos Contains para mayor flexibilidad (ej: 'Gambia' encuentra 'Gambia, The')
            return await GetSpecificIndicator(country, year, "Total greenhouse gas emissions");
        }

        // =========================================================
        // HERRAMIENTA 2: PIB PER CÁPITA
        // =========================================================
        [McpServerTool(Name = "GetGdpPerCapita")]
        [Description("Obtiene el PIB per cápita (USD)")]
        public static async Task<string> GetGdpPerCapita(string country, int year)
        {
            Console.WriteLine($"[MCP Tool] PIB -> {country}, {year}");
            return await GetSpecificIndicator(country, year, "GDP per capita");
        }

        // =========================================================
        // HERRAMIENTA 3: EFECTIVIDAD GUBERNAMENTAL (Nueva)
        // =========================================================
        [McpServerTool(Name = "GetGovernmentEffectiveness")]
        [Description("Obtiene el índice 'Government Effectiveness: Estimate' (-2.5 a 2.5)")]
        public static async Task<string> GetGovernmentEffectiveness(string country, int year)
        {
            Console.WriteLine($"[MCP Tool] Gobierno -> {country}, {year}");
            return await GetSpecificIndicator(country, year, "Government Effectiveness: Estimate");
        }

        // =========================================================
        // HERRAMIENTA 4: CALIDAD ADMINISTRACIÓN PÚBLICA - CPIA (Nueva)
        // =========================================================
        [McpServerTool(Name = "GetCpiaRating")]
        [Description("Obtiene el índice CPIA (1=low to 6=high)")]
        public static async Task<string> GetCpiaRating(string country, int year)
        {
            Console.WriteLine($"[MCP Tool] CPIA -> {country}, {year}");
            return await GetSpecificIndicator(country, year, "CPIA quality of public administration rating");
        }

        // =========================================================
        // HERRAMIENTA 5: LISTAR PAÍSES (Nueva)
        // =========================================================
        [McpServerTool(Name = "ListAllCountries")]
        [Description("Devuelve una lista de todos los países disponibles en la base de datos")]
        public static async Task<string> ListAllCountries()
        {
            Console.WriteLine("[MCP Tool] Listar Países");
            try
            {
                var allData = await FetchDataFromApiAsync();

                var countries = allData
                    .Select(c => c.CountryName)
                    .Distinct()
                    .OrderBy(n => n)
                    .ToList();

                if (countries.Count == 0) return "No hay países registrados.";

                return $"Países disponibles ({countries.Count}):\n" + string.Join(", ", countries);
            }
            catch (Exception ex)
            {
                return $"Error al listar países: {ex.Message}";
            }
        }

        // MÉTODO AUXILIAR PRIVADO (Para no repetir lógica de búsqueda)
        private static async Task<string> GetSpecificIndicator(string country, int year, string indicatorNamePart)
        {
            try
            {
                var allData = await FetchDataFromApiAsync();

                // 1. Filtrar por País (Usando Contains para flexibilidad: 'Gambia' -> 'Gambia, The')
                // 2. Filtrar por Nombre de Indicador (SeriesName)
                var records = allData.Where(e =>
                    e.CountryName.Contains(country, StringComparison.OrdinalIgnoreCase) &&
                    e.SeriesName.Contains(indicatorNamePart, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (!records.Any())
                    return $"No se encontraron datos de '{indicatorNamePart}' para el país '{country}'.";

                // Si hay varios (ej: duplicados), cogemos el primero
                var record = records.First();

                var yearlyData = record.YearlyEmissions.FirstOrDefault(y => y.Year == year);

                if (yearlyData == null)
                    return $"Datos no disponibles para {record.CountryName} en el año {year}.";

                return $"{indicatorNamePart} en {record.CountryName} ({year}): {yearlyData.Value}";
            }
            catch (Exception ex)
            {
                return $"Error consultando API: {ex.Message}";
            }
        }

        private class LoginResult
        {
            public string Token { get; set; } = "";
        }
    }
}
