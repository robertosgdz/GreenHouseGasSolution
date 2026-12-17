// Ubicación: src/GreenHouseGas.Infrastructure/Services/CsvLoaderService.cs

using CsvHelper;
using CsvHelper.Configuration;
using GreenHouseGas.Core.Models;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GreenHouseGas.Infrastructure.Services
{
    public class CsvLoaderService
    {
        public Task<IEnumerable<GreenHouseGasEmission>> LoadEmissionsFromCsvAsync(string filePath)
        {
            // La configuración ahora es mucho más simple.
            // Le decimos a CsvHelper que los números en el fichero usan la coma como separador decimal,
            // que es el estándar en la cultura francesa ("fr-FR").
            var config = new CsvConfiguration(new CultureInfo("fr-FR"))
            {
                // Ignora si una columna del CSV no existe como propiedad en nuestro modelo.
                MissingFieldFound = null,
                Delimiter = ",",
            };

            // Usamos 'using' para asegurarnos de que los recursos se liberen correctamente.
            using var reader = new StreamReader(filePath);
            using var csv = new CsvReader(reader, config);

            // Leemos la cabecera para poder acceder a las columnas por su nombre.
            csv.Read();
            csv.ReadHeader();
            // Guardamos los nombres de las columnas para iterar sobre ellas.
            var headerRecord = csv.HeaderRecord ?? throw new InvalidDataException("El CSV no tiene cabecera.");

            var records = new List<GreenHouseGasEmission>();

            // CsvHelper leerá el fichero línea por línea hasta el final.
            // Dentro del método LoadEmissionsFromCsvAsync en CsvLoaderService.cs

            while (csv.Read())
            {
                var record = new GreenHouseGasEmission
                {
                    CountryName = csv.GetField<string>("Country Name") ?? "",
                    SeriesName = csv.GetField<string>("Series Name") ?? "",
                    YearlyEmissions = new List<YearlyData>() // Inicializamos la lista
                };

                foreach (var header in headerRecord)
                {
                    var match = Regex.Match(header, @"\d{4}");
                    if (match.Success && int.TryParse(match.Value, out int year))
                    {
                        var value = csv.GetField<double?>(header);
                        if (value.HasValue)
                        {
                            // En lugar de añadir a un diccionario, creamos un objeto YearlyData
                            record.YearlyEmissions.Add(new YearlyData
                            {
                                Year = year,
                                Value = value.Value
                            });
                        }
                    }
                }
                records.Add(record);
            }

            // Como CsvHelper no es asíncrono en este modo, envolvemos el resultado síncrono
            // en una tarea ya completada para cumplir con la firma del método.
            return Task.FromResult<IEnumerable<GreenHouseGasEmission>>(records);
        }
    }
}