namespace GreenHouseGas.ChatMcp
{
    public static class HttpApi
    {
        // Cliente HTTP para la API. El certificado de desarrollo de ASP.NET solo se acepta
        // sin comprobar cuando la API está en este mismo ordenador; con cualquier otra dirección
        // se valida como siempre.
        public static HttpClient Crear(string direccion)
        {
            var uri = new Uri(direccion);
            var handler = new HttpClientHandler();
            if (uri.IsLoopback)
                handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
            return new HttpClient(handler) { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(30) };
        }
    }
}
