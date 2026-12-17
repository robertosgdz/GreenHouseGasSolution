using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GreenHouseGas.ChatMcp
{
    // Enrutador manual: se ejecuta primero y reconoce las preguntas con palabras clave.
    // Si no está seguro (falta el país o el año), devuelve null y la pregunta pasa a la IA.
    public static class EnrutadorReglas
    {
        public static LlamadaHerramienta? Enrutar(string texto)
        {
            var t = Normalizar(texto);
            if (t.Length == 0) return null;

            var anio = Regex.Match(t, @"\b(19|20)\d{2}\b");

            // Lista de países: solo si no pregunta por un año concreto
            if (!anio.Success && Regex.IsMatch(t, @"\b(lista|listar|list|paises|countries)\b"))
                return LlamadaHerramienta.Crear(Herramientas.Paises);

            if (!anio.Success) return null;
            var pais = BuscarPais(t);
            if (pais == null) return null;
            int year = int.Parse(anio.Value);

            if (Regex.IsMatch(t, @"\b(emision|emisiones|gases|greenhouse|co2|contaminacion|contamina)\b"))
                return LlamadaHerramienta.Crear(Herramientas.Emisiones, pais, year);
            if (Regex.IsMatch(t, @"\b(pib|gdp|riqueza|per capita|economia)\b"))
                return LlamadaHerramienta.Crear(Herramientas.Pib, pais, year);
            if (Regex.IsMatch(t, @"\b(gobierno|government|efectividad|eficacia|effectiveness)\b"))
                return LlamadaHerramienta.Crear(Herramientas.Gobierno, pais, year);
            if (Regex.IsMatch(t, @"\b(cpia|administracion|administration|calidad|quality|rating|nota)\b"))
                return LlamadaHerramienta.Crear(Herramientas.Cpia, pais, year);

            return null;
        }

        // Busca un país del dataset en el texto. Gana el nombre más largo:
        // así "south sudan" no se confunde con "sudan" ni "nigeria" con "niger".
        public static string? BuscarPais(string texto)
        {
            var t = Normalizar(texto);
            return Paises.Keys
                .OrderByDescending(k => k.Length)
                .Where(k => Regex.IsMatch(t, $@"\b{Regex.Escape(k)}\b"))
                .Select(k => Paises[k])
                .FirstOrDefault();
        }

        // Convierte el nombre que da la IA en el del dataset (primero el nombre exacto,
        // después los nombres conocidos). Devuelve null si el país no está en los datos.
        public static string? NombreEnDataset(string pais)
        {
            var exacto = Paises.Values.FirstOrDefault(v => v.Equals(pais.Trim(), StringComparison.OrdinalIgnoreCase));
            return exacto ?? BuscarPais(pais);
        }

        // Minúsculas y sin tildes, para que "País" y "pais" sean lo mismo
        public static string Normalizar(string texto)
        {
            var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (var c in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        // Nombre en el texto (sin tildes) -> nombre exacto en el dataset del Banco Mundial
        private static readonly Dictionary<string, string> Paises = new()
        {
            ["algeria"] = "Algeria", ["argelia"] = "Algeria",
            ["angola"] = "Angola",
            ["benin"] = "Benin",
            ["botswana"] = "Botswana", ["botsuana"] = "Botswana",
            ["burkina faso"] = "Burkina Faso",
            ["burundi"] = "Burundi",
            ["cabo verde"] = "Cabo Verde", ["cape verde"] = "Cabo Verde",
            ["cameroon"] = "Cameroon", ["camerun"] = "Cameroon",
            ["central african republic"] = "Central African Republic", ["republica centroafricana"] = "Central African Republic",
            ["chad"] = "Chad",
            ["comoros"] = "Comoros", ["comoras"] = "Comoros",
            ["congo"] = "Congo, Rep.", ["republica del congo"] = "Congo, Rep.",
            ["rdc"] = "Congo, Dem. Rep.", ["republica democratica del congo"] = "Congo, Dem. Rep.", ["democratic republic of the congo"] = "Congo, Dem. Rep.",
            ["cote d'ivoire"] = "Cote d'Ivoire", ["costa de marfil"] = "Cote d'Ivoire", ["ivory coast"] = "Cote d'Ivoire",
            ["djibouti"] = "Djibouti", ["yibuti"] = "Djibouti",
            ["egypt"] = "Egypt, Arab Rep.", ["egipto"] = "Egypt, Arab Rep.",
            ["equatorial guinea"] = "Equatorial Guinea", ["guinea ecuatorial"] = "Equatorial Guinea",
            ["eritrea"] = "Eritrea",
            ["eswatini"] = "Eswatini", ["suazilandia"] = "Eswatini",
            ["ethiopia"] = "Ethiopia", ["etiopia"] = "Ethiopia",
            ["gabon"] = "Gabon",
            ["gambia"] = "Gambia, The",
            ["ghana"] = "Ghana",
            ["guinea"] = "Guinea",
            ["guinea-bissau"] = "Guinea-Bissau", ["guinea bissau"] = "Guinea-Bissau",
            ["kenya"] = "Kenya", ["kenia"] = "Kenya",
            ["lesotho"] = "Lesotho", ["lesoto"] = "Lesotho",
            ["liberia"] = "Liberia",
            ["libya"] = "Libya", ["libia"] = "Libya",
            ["madagascar"] = "Madagascar",
            ["malawi"] = "Malawi", ["malaui"] = "Malawi",
            ["mali"] = "Mali",
            ["mauritania"] = "Mauritania",
            ["mauritius"] = "Mauritius", ["mauricio"] = "Mauritius",
            ["morocco"] = "Morocco", ["marruecos"] = "Morocco",
            ["mozambique"] = "Mozambique",
            ["namibia"] = "Namibia",
            ["niger"] = "Niger",
            ["nigeria"] = "Nigeria",
            ["russia"] = "Russian Federation", ["rusia"] = "Russian Federation", ["russian federation"] = "Russian Federation",
            ["rwanda"] = "Rwanda", ["ruanda"] = "Rwanda",
            ["sao tome"] = "Sao Tome and Principe", ["santo tome"] = "Sao Tome and Principe",
            ["senegal"] = "Senegal",
            ["seychelles"] = "Seychelles",
            ["sierra leone"] = "Sierra Leone", ["sierra leona"] = "Sierra Leone",
            ["somalia"] = "Somalia",
            ["south africa"] = "South Africa", ["sudafrica"] = "South Africa",
            ["south sudan"] = "South Sudan", ["sudan del sur"] = "South Sudan",
            ["sudan"] = "Sudan",
            ["tanzania"] = "Tanzania",
            ["togo"] = "Togo",
            ["tunisia"] = "Tunisia", ["tunez"] = "Tunisia",
            ["uganda"] = "Uganda",
            ["zambia"] = "Zambia",
            ["zimbabwe"] = "Zimbabwe", ["zimbabue"] = "Zimbabwe",
        };
    }
}
