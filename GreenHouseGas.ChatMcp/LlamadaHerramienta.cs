namespace GreenHouseGas.ChatMcp
{
    // Herramienta del servidor MCP que hay que ejecutar y con qué argumentos
    public sealed class LlamadaHerramienta
    {
        public string Nombre { get; init; } = "";
        public Dictionary<string, object?> Argumentos { get; init; } = new();

        public static LlamadaHerramienta Crear(string nombre, string? pais = null, int? anio = null)
        {
            var argumentos = new Dictionary<string, object?>();
            if (pais != null) argumentos["country"] = pais;
            if (anio != null) argumentos["year"] = anio;
            return new LlamadaHerramienta { Nombre = nombre, Argumentos = argumentos };
        }
    }

    // Lo que devuelve el chat: la respuesta y quién decidió la herramienta
    public sealed record RespuestaChat(string Texto, string? Enrutador = null, string? Herramienta = null);

    public static class Herramientas
    {
        public const string Emisiones = "GetGreenhouseGasEmission";
        public const string Pib = "GetGdpPerCapita";
        public const string Gobierno = "GetGovernmentEffectiveness";
        public const string Cpia = "GetCpiaRating";
        public const string Paises = "ListAllCountries";

        public static readonly IReadOnlySet<string> Todas =
            new HashSet<string> { Emisiones, Pib, Gobierno, Cpia, Paises };
    }
}
