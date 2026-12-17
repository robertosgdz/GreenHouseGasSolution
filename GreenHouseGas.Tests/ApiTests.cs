using GreenHouseGas.Core.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace GreenHouseGas.Tests;

// Los tests que usan los datos en memoria no se ejecutan a la vez: la lista es compartida
[CollectionDefinition("Memoria", DisableParallelization = true)]
public class ColeccionMemoria { }

// Arranca la API real en memoria, con un MySQL que no existe
public class ApiDePrueba : WebApplicationFactory<Program>
{
    // Por defecto: arranca en memoria y con usuario configurado
    public string ModoInicial { get; init; } = "InMemory";
    public bool ConUsuario { get; init; } = true;
    // Por defecto, un MySQL que no existe (puerto 1)
    public string CadenaMySql { get; init; } = "Server=127.0.0.1;Port=1;Database=Nada;Uid=root;Connect Timeout=2;";

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("PersistenceMode", ModoInicial);
        builder.UseSetting("ConnectionStrings:DefaultConnection", CadenaMySql);
        builder.UseSetting("Auth:Usuario", ConUsuario ? "prueba" : "");
        builder.UseSetting("Auth:Clave", ConUsuario ? "clave-de-prueba" : "");
    }

    public async Task<HttpClient> ClienteConSesionAsync()
    {
        var cliente = CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("api/auth/login", new { username = "prueba", password = "clave-de-prueba" });
        respuesta.EnsureSuccessStatusCode();
        var token = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }
}

[Collection("Memoria")]
public class ApiTests : IClassFixture<ApiDePrueba>
{
    private readonly ApiDePrueba _api;

    public ApiTests(ApiDePrueba api) => _api = api;

    [Fact]
    public async Task Sin_sesion_no_deja_ver_los_datos()
    {
        var respuesta = await _api.CreateClient().GetAsync("api/emissions");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Rechaza_una_contrasenia_incorrecta()
    {
        var respuesta = await _api.CreateClient().PostAsJsonAsync("api/auth/login", new { username = "prueba", password = "mala" });
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Carga_el_CSV_en_memoria_aunque_MySQL_este_apagado()
    {
        var cliente = await _api.ClienteConSesionAsync();

        (await cliente.PostAsync("api/admin/load-data", null)).EnsureSuccessStatusCode();
        var datos = await cliente.GetFromJsonAsync<List<GreenHouseGasEmission>>("api/emissions");

        Assert.Equal(220, datos!.Count);
    }

    [Fact]
    public async Task Si_MySQL_no_responde_no_cambia_de_modo()
    {
        var cliente = await _api.ClienteConSesionAsync();

        var cambio = await cliente.PostAsync("api/admin/set-persistence/MySql", null);
        var modo = await cliente.GetFromJsonAsync<JsonElement>("api/admin/persistence");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, cambio.StatusCode);
        Assert.Contains("MySQL", await cambio.Content.ReadAsStringAsync());
        Assert.Equal("InMemory", modo.GetProperty("mode").GetString());
    }

    [Fact]
    public async Task Crea_edita_y_borra_un_registro()
    {
        var cliente = await _api.ClienteConSesionAsync();
        var nuevo = new { countryName = "Prueba", seriesName = "GDP per capita (current US$)", yearlyEmissions = new[] { new { year = 2020, value = 10.0 } } };

        var creado = await (await cliente.PostAsJsonAsync("api/emissions/single", nuevo)).Content.ReadFromJsonAsync<GreenHouseGasEmission>();
        creado!.YearlyEmissions[0].Value = 20;
        var editado = await cliente.PutAsJsonAsync($"api/emissions/{creado.Id}", creado);
        var leido = await cliente.GetFromJsonAsync<GreenHouseGasEmission>($"api/emissions/{creado.Id}");
        var borrado = await cliente.DeleteAsync($"api/emissions/{creado.Id}");

        Assert.Equal(HttpStatusCode.NoContent, editado.StatusCode);
        Assert.Equal(20, leido!.YearlyEmissions[0].Value);
        Assert.Equal(HttpStatusCode.NoContent, borrado.StatusCode);
    }

    [Fact]
    public async Task Editar_un_registro_que_no_existe_da_404()
    {
        var cliente = await _api.ClienteConSesionAsync();
        var registro = new { id = 999999, countryName = "Nada", seriesName = "Nada", yearlyEmissions = Array.Empty<object>() };

        var respuesta = await cliente.PutAsJsonAsync("api/emissions/999999", registro);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("", "GDP per capita", 2020)]   // país vacío
    [InlineData("Kenya", "", 2020)]            // serie vacía
    [InlineData("Kenya", "GDP per capita", 3000)] // año imposible
    public async Task Valida_los_campos(string pais, string serie, int anio)
    {
        var cliente = await _api.ClienteConSesionAsync();
        var nuevo = new { countryName = pais, seriesName = serie, yearlyEmissions = new[] { new { year = anio, value = 1.0 } } };

        var respuesta = await cliente.PostAsJsonAsync("api/emissions/single", nuevo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }
}

[Collection("Memoria")]
public class ApiConfiguracionTests
{
    [Fact]
    public async Task Arranca_con_el_modo_de_la_configuracion_y_explica_si_MySQL_falla()
    {
        await using var api = new ApiDePrueba { ModoInicial = "MySql" };
        var cliente = await api.ClienteConSesionAsync();

        var modo = await cliente.GetFromJsonAsync<JsonElement>("api/admin/persistence");
        var datos = await cliente.GetAsync("api/emissions");

        Assert.Equal("MySql", modo.GetProperty("mode").GetString());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, datos.StatusCode);
        Assert.Contains("No se puede conectar con MySQL", await datos.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sin_usuario_configurado_no_deja_entrar_a_nadie()
    {
        await using var api = new ApiDePrueba { ConUsuario = false };

        var respuesta = await api.CreateClient().PostAsJsonAsync("api/auth/login", new { username = "admin", password = "1234" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, respuesta.StatusCode);
    }
}
