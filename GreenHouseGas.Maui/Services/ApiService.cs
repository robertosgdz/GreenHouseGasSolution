using GreenHouseGas.ChatMcp;
using GreenHouseGas.Core.DTOs;
using GreenHouseGas.Core.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace GreenHouseGas.Maui.Services
{
    // Error de la API con un mensaje que se puede enseñar tal cual
    public sealed class ApiException(string mensaje) : Exception(mensaje);

    // Todas las llamadas a la API. Son asíncronas para no bloquear la interfaz.
    public sealed class ApiService
    {
        private HttpClient _http = new();
        private string _usuario = "";
        private string _clave = "";

        // En el emulador de Android, el ordenador anfitrión es 10.0.2.2
        public static string DireccionPorDefecto =>
            DeviceInfo.Platform == DevicePlatform.Android ? "https://10.0.2.2:7265" : "https://localhost:7265";

        public string Direccion { get; private set; } = DireccionPorDefecto;
        public bool Conectado { get; private set; }

        // Datos para que el chat MCP entre en la API con el mismo usuario
        public OpcionesChat? OpcionesChat => Conectado ? new OpcionesChat(Direccion, _usuario, _clave) : null;

        public async Task IniciarSesionAsync(string direccion, string usuario, string clave)
        {
            CerrarSesion();
            Direccion = direccion.Trim().TrimEnd('/');
            _http = CrearHttp(Direccion);

            var respuesta = await Enviar(() => _http.PostAsJsonAsync("api/auth/login", new { Username = usuario, Password = clave }));
            var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            var token = json.GetProperty("token").GetString();

            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            _usuario = usuario;
            _clave = clave;
            Conectado = true;
        }

        public void CerrarSesion()
        {
            Conectado = false;
            _usuario = _clave = "";
            _http.DefaultRequestHeaders.Authorization = null;
        }

        public async Task<List<GreenHouseGasEmission>> ObtenerTodosAsync()
        {
            var respuesta = await Enviar(() => _http.GetAsync("api/emissions"));
            return await respuesta.Content.ReadFromJsonAsync<List<GreenHouseGasEmission>>() ?? new();
        }

        public async Task<GreenHouseGasEmission> ObtenerAsync(int id)
        {
            var respuesta = await Enviar(() => _http.GetAsync($"api/emissions/{id}"));
            return (await respuesta.Content.ReadFromJsonAsync<GreenHouseGasEmission>())!;
        }

        public Task CrearAsync(EmissionCreateDto nuevo) =>
            Enviar(() => _http.PostAsJsonAsync("api/emissions/single", nuevo));

        public Task ActualizarAsync(GreenHouseGasEmission registro) =>
            Enviar(() => _http.PutAsJsonAsync($"api/emissions/{registro.Id}", registro));

        public Task BorrarAsync(int id) =>
            Enviar(() => _http.DeleteAsync($"api/emissions/{id}"));

        public async Task<string> ObtenerModoAsync()
        {
            var respuesta = await Enviar(() => _http.GetAsync("api/admin/persistence"));
            return (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mode").GetString() ?? "?";
        }

        public Task<string> CambiarModoAsync(string modo) =>
            EnviarConMensaje(() => _http.PostAsync($"api/admin/set-persistence/{modo}", null));

        public Task<string> CargarCsvAsync() =>
            EnviarConMensaje(() => _http.PostAsync("api/admin/load-data", null));

        private async Task<string> EnviarConMensaje(Func<Task<HttpResponseMessage>> llamada)
        {
            var respuesta = await Enviar(llamada);
            return LeerMensaje(await respuesta.Content.ReadAsStringAsync()) ?? "Hecho.";
        }

        // Hace la llamada y convierte cualquier fallo en un mensaje claro
        private async Task<HttpResponseMessage> Enviar(Func<Task<HttpResponseMessage>> llamada)
        {
            HttpResponseMessage respuesta;
            try
            {
                respuesta = await llamada();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new ApiException($"No se puede conectar con la API en {Direccion}. ¿Está arrancada?");
            }

            if (respuesta.IsSuccessStatusCode) return respuesta;

            var cuerpo = await respuesta.Content.ReadAsStringAsync();
            throw new ApiException(respuesta.StatusCode switch
            {
                HttpStatusCode.Unauthorized when Conectado => "La sesión ha caducado. Vuelve a iniciar sesión.",
                HttpStatusCode.Unauthorized => "Usuario o contraseña incorrectos.",
                HttpStatusCode.NotFound => "El registro ya no existe.",
                _ => LeerMensaje(cuerpo) ?? $"La API ha respondido con un error ({(int)respuesta.StatusCode})."
            });
        }

        // Saca el texto útil de una respuesta de error: {"message": ...} o los errores de validación
        private static string? LeerMensaje(string cuerpo)
        {
            try
            {
                using var doc = JsonDocument.Parse(cuerpo);
                var raiz = doc.RootElement;
                if (raiz.ValueKind != JsonValueKind.Object) return null;
                if (raiz.TryGetProperty("message", out var m)) return m.GetString();
                if (raiz.TryGetProperty("errors", out var errores))
                    return string.Join("\n", errores.EnumerateObject().SelectMany(e => e.Value.EnumerateArray()).Select(v => v.GetString()));
            }
            catch (JsonException) { }
            return null;
        }

        // El certificado de desarrollo de la API solo se acepta sin comprobar si la API
        // está en este ordenador (o en el anfitrión del emulador de Android)
        private static HttpClient CrearHttp(string direccion)
        {
            var uri = new Uri(direccion);
            var handler = new HttpClientHandler();
            if (uri.IsLoopback || uri.Host == "10.0.2.2")
                handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
            return new HttpClient(handler) { BaseAddress = new Uri(direccion + "/"), Timeout = TimeSpan.FromSeconds(30) };
        }
    }
}
