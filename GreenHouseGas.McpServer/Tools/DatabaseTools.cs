using GreenHouseGas.Core.Models;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace GreenHouseGas.McpServer.Tools
{
    // Herramientas que el servidor MCP ofrece a la IA. Consultan los datos a través de la API.
    [McpServerToolType]
    public static class DatabaseTools
    {
        // Dirección y usuario de la API. Los pone el cliente MCP al lanzar el servidor (variables de entorno),
        // así no hay ninguna contraseña escrita en el código.
        private static readonly Uri ApiUrl = new(Environment.GetEnvironmentVariable("GHG_API_URL") ?? "https://localhost:7265");
        private static readonly string? Usuario = Environment.GetEnvironmentVariable("GHG_USUARIO");
        private static readonly string? Clave = Environment.GetEnvironmentVariable("GHG_CLAVE");

        private static readonly HttpClient Http = CrearHttp();
        private static string _token = "";

        // El certificado de desarrollo de la API solo se acepta sin comprobar si la API está en este ordenador
        private static HttpClient CrearHttp()
        {
            var handler = new HttpClientHandler();
            if (ApiUrl.IsLoopback)
                handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
            return new HttpClient(handler) { BaseAddress = ApiUrl, Timeout = TimeSpan.FromSeconds(30) };
        }

        [McpServerTool(Name = "GetGreenhouseGasEmission")]
        [Description("Obtiene las emisiones totales de gases de efecto invernadero de un país en un año, en millones de toneladas de CO2 equivalente (Mt CO2e), incluido el uso del suelo (LULUCF).")]
        public static Task<string> GetGreenhouseGasEmission(string country, int year) =>
            Consultar(country, year, Indicadores.Emisiones);

        [McpServerTool(Name = "GetGdpPerCapita")]
        [Description("Obtiene el PIB per cápita de un país en un año, en dólares estadounidenses actuales.")]
        public static Task<string> GetGdpPerCapita(string country, int year) =>
            Consultar(country, year, Indicadores.Pib);

        [McpServerTool(Name = "GetGovernmentEffectiveness")]
        [Description("Obtiene el índice de eficacia del gobierno de un país en un año, de -2,5 (peor) a 2,5 (mejor).")]
        public static Task<string> GetGovernmentEffectiveness(string country, int year) =>
            Consultar(country, year, Indicadores.Gobierno);

        [McpServerTool(Name = "GetCpiaRating")]
        [Description("Obtiene la nota CPIA de calidad de la administración pública de un país en un año, de 1 (baja) a 6 (alta).")]
        public static Task<string> GetCpiaRating(string country, int year) =>
            Consultar(country, year, Indicadores.Cpia);

        [McpServerTool(Name = "ListAllCountries")]
        [Description("Devuelve la lista de todos los países disponibles en la base de datos.")]
        public static async Task<string> ListAllCountries()
        {
            Log("Herramienta: listar países");
            try
            {
                return Indicadores.ListarPaises(await ObtenerDatosAsync());
            }
            catch (Exception ex)
            {
                return $"Error al listar países: {ex.Message}";
            }
        }

        private static async Task<string> Consultar(string country, int year, Indicador indicador)
        {
            Log($"Herramienta: {indicador.Nombre} de {country} en {year}");
            try
            {
                return Indicadores.Buscar(await ObtenerDatosAsync(), country, year, indicador);
            }
            catch (Exception ex)
            {
                return $"Error consultando la API: {ex.Message}";
            }
        }

        private static async Task<List<GreenHouseGasEmission>> ObtenerDatosAsync()
        {
            await IniciarSesionAsync();
            var respuesta = await Http.GetAsync("api/emissions");

            // Si el token ha caducado, se inicia sesión de nuevo una vez
            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            {
                _token = "";
                await IniciarSesionAsync();
                respuesta = await Http.GetAsync("api/emissions");
            }

            if (!respuesta.IsSuccessStatusCode)
                throw new InvalidOperationException($"la API ha respondido {(int)respuesta.StatusCode}.");

            return await respuesta.Content.ReadFromJsonAsync<List<GreenHouseGasEmission>>() ?? new();
        }

        private static async Task IniciarSesionAsync()
        {
            if (!string.IsNullOrEmpty(_token)) return;
            if (string.IsNullOrEmpty(Usuario) || string.IsNullOrEmpty(Clave))
                throw new InvalidOperationException("el servidor MCP no tiene usuario para la API (GHG_USUARIO y GHG_CLAVE).");

            var respuesta = await Http.PostAsJsonAsync("api/auth/login", new { Username = Usuario, Password = Clave });
            if (!respuesta.IsSuccessStatusCode)
                throw new InvalidOperationException($"no se pudo iniciar sesión en la API ({(int)respuesta.StatusCode}).");

            var resultado = await respuesta.Content.ReadFromJsonAsync<RespuestaLogin>();
            _token = resultado?.Token ?? "";
            Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }

        // En un servidor MCP por stdio, la salida estándar es el canal del protocolo:
        // los mensajes para las personas van a la salida de errores.
        private static void Log(string mensaje) => Console.Error.WriteLine($"[MCP] {mensaje}");

        private sealed class RespuestaLogin
        {
            public string Token { get; set; } = "";
        }
    }
}
