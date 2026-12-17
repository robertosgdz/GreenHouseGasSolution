using System.Globalization;

namespace GreenHouseGas.Maui.Models
{
    // Las cuatro series del dataset del Banco Mundial, con un nombre corto y su unidad
    public sealed record Serie(string Nombre, string Corto, string Unidad)
    {
        public override string ToString() => Corto;
    }

    public static class Series
    {
        public static readonly IReadOnlyList<Serie> Todas = new[]
        {
            new Serie("Total greenhouse gas emissions including LULUCF (Mt CO2e)", "Emisiones de gases", "Mt CO2e"),
            new Serie("GDP per capita (current US$)", "PIB per cápita", "US$"),
            new Serie("Government Effectiveness: Estimate", "Eficacia del gobierno", "de -2,5 a 2,5"),
            new Serie("CPIA quality of public administration rating (1=low to 6=high)", "Nota CPIA", "de 1 a 6"),
        };

        public static Serie? Buscar(string nombre) =>
            Todas.FirstOrDefault(s => s.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase));

        public static string NombreCorto(string nombre) => Buscar(nombre)?.Corto ?? nombre;

        public static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

        // Acepta coma o punto como separador decimal
        public static bool LeerNumero(string? texto, out double valor)
        {
            texto = (texto ?? "").Trim().Replace(" ", "");
            if (texto.Contains('.') && !texto.Contains(','))
                return double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out valor);
            return double.TryParse(texto, NumberStyles.Float | NumberStyles.AllowThousands, Es, out valor);
        }
    }
}
