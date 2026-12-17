using GreenHouseGas.Core.Models;
using System.Globalization;

namespace GreenHouseGas.McpServer.Tools
{
    // Cómo se busca y se presenta cada indicador del dataset.
    // En el CSV del Banco Mundial un 0 significa "sin dato" en emisiones, PIB y CPIA
    // (la nota CPIA va de 1 a 6). En la eficacia del gobierno el 0 es un valor real.
    public sealed record Indicador(string Nombre, string Serie, Func<double, string> Formato, bool CeroEsSinDato = false);

    public static class Indicadores
    {
        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

        public static readonly Indicador Emisiones = new(
            "Emisiones de gases de efecto invernadero", "Total greenhouse gas emissions",
            v => $"{v.ToString("N1", Es)} millones de toneladas de CO2 equivalente", CeroEsSinDato: true);

        public static readonly Indicador Pib = new(
            "PIB per cápita", "GDP per capita",
            v => $"{v.ToString("N0", Es)} dólares", CeroEsSinDato: true);

        public static readonly Indicador Gobierno = new(
            "Eficacia del gobierno", "Government Effectiveness",
            v => $"{v.ToString("N2", Es)} (escala de -2,5 a 2,5)");

        public static readonly Indicador Cpia = new(
            "Nota CPIA de la administración pública", "CPIA quality of public administration",
            v => $"{v.ToString("N1", Es)} (escala de 1 a 6)", CeroEsSinDato: true);

        public static string Buscar(IEnumerable<GreenHouseGasEmission> datos, string pais, int anio, Indicador indicador)
        {
            var serie = datos
                .Where(e => e.SeriesName.Contains(indicador.Serie, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Primero el nombre exacto; si no, el que lo contiene. Así "Sudan" no devuelve "South Sudan".
            var registro = serie.FirstOrDefault(e => e.CountryName.Equals(pais.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? serie.Where(e => e.CountryName.Contains(pais.Trim(), StringComparison.OrdinalIgnoreCase))
                        .OrderBy(e => e.CountryName.Length)
                        .FirstOrDefault();

            if (registro == null)
                return $"No hay datos de {indicador.Nombre.ToLower(Es)} para el país '{pais}'.";

            var valor = registro.YearlyEmissions.FirstOrDefault(y => y.Year == anio);
            if (valor == null || (indicador.CeroEsSinDato && valor.Value == 0))
                return $"No hay dato de {indicador.Nombre.ToLower(Es)} para {registro.CountryName} en {anio}.";

            return $"{indicador.Nombre} de {registro.CountryName} en {anio}: {indicador.Formato(valor.Value)}.";
        }

        public static string ListarPaises(IEnumerable<GreenHouseGasEmission> datos)
        {
            var paises = datos.Select(e => e.CountryName).Distinct().OrderBy(n => n).ToList();
            return paises.Count == 0
                ? "No hay países cargados. Carga primero los datos del CSV."
                : $"Países disponibles ({paises.Count}): {string.Join(", ", paises)}";
        }
    }
}
