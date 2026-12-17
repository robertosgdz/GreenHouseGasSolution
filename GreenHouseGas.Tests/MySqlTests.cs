using GreenHouseGas.Core.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GreenHouseGas.Tests;

// Solo se ejecuta si hay un MySQL de pruebas: variable MYSQL_PRUEBAS con la cadena de conexión
// (en GitHub Actions, o con el compose.yaml del proyecto)
public sealed class ConMySqlFactAttribute : FactAttribute
{
    public static string? Cadena => Environment.GetEnvironmentVariable("MYSQL_PRUEBAS");

    public ConMySqlFactAttribute()
    {
        if (string.IsNullOrEmpty(Cadena))
            Skip = "Sin MySQL de pruebas (variable MYSQL_PRUEBAS).";
    }
}

[Collection("Memoria")]
public class MySqlTests
{
    [ConMySqlFact]
    public async Task Guarda_y_edita_los_datos_en_MySQL()
    {
        await using var api = new ApiDePrueba { CadenaMySql = ConMySqlFactAttribute.Cadena! };
        var cliente = await api.ClienteConSesionAsync();

        // Al cambiar a MySQL se crean las tablas y se cargan los datos del CSV
        (await cliente.PostAsync("api/admin/set-persistence/MySql", null)).EnsureSuccessStatusCode();
        (await cliente.PostAsync("api/admin/load-data", null)).EnsureSuccessStatusCode();
        var datos = await cliente.GetFromJsonAsync<List<GreenHouseGasEmission>>("api/emissions");
        Assert.Equal(220, datos!.Count);
        Assert.Equal(1320, datos.Sum(d => d.YearlyEmissions.Count));

        // Crear, editar y borrar un registro
        var nuevo = new { countryName = "Prueba", seriesName = "GDP per capita (current US$)", yearlyEmissions = new[] { new { year = 2020, value = 10.0 } } };
        var creado = await (await cliente.PostAsJsonAsync("api/emissions/single", nuevo)).Content.ReadFromJsonAsync<GreenHouseGasEmission>();
        creado!.YearlyEmissions[0].Value = 20;
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PutAsJsonAsync($"api/emissions/{creado.Id}", creado)).StatusCode);
        var leido = await cliente.GetFromJsonAsync<GreenHouseGasEmission>($"api/emissions/{creado.Id}");
        Assert.Equal(20, leido!.YearlyEmissions[0].Value);
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.DeleteAsync($"api/emissions/{creado.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"api/emissions/{creado.Id}")).StatusCode);

        // Importar otra vez no duplica los datos
        (await cliente.PostAsync("api/admin/load-data", null)).EnsureSuccessStatusCode();
        Assert.Equal(220, (await cliente.GetFromJsonAsync<List<JsonElement>>("api/emissions"))!.Count);
    }
}
