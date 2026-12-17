using GreenHouseGas.ChatMcp;

namespace GreenHouseGas.Tests;

public class EnrutadorReglasTests
{
    [Theory]
    [InlineData("Dame las emisiones de Kenia en 2020", Herramientas.Emisiones, "Kenya", 2020)]
    [InlineData("emisión de CO2 de Marruecos 2019", Herramientas.Emisiones, "Morocco", 2019)]
    [InlineData("PIB per cápita de Egipto en 2021", Herramientas.Pib, "Egypt, Arab Rep.", 2021)]
    [InlineData("eficacia del gobierno de Ghana en 2018", Herramientas.Gobierno, "Ghana", 2018)]
    [InlineData("nota cpia de la república democrática del congo en 2022", Herramientas.Cpia, "Congo, Dem. Rep.", 2022)]
    [InlineData("emisiones de South Sudan en 2020", Herramientas.Emisiones, "South Sudan", 2020)]
    [InlineData("emisiones de Sudan en 2020", Herramientas.Emisiones, "Sudan", 2020)]
    [InlineData("pib de Nigeria en 2020", Herramientas.Pib, "Nigeria", 2020)]
    [InlineData("pib de Niger en 2020", Herramientas.Pib, "Niger", 2020)]
    [InlineData("pib de Somalia en 2020", Herramientas.Pib, "Somalia", 2020)]
    public void Reconoce_la_herramienta_el_pais_y_el_anio(string pregunta, string herramienta, string pais, int anio)
    {
        var llamada = EnrutadorReglas.Enrutar(pregunta);

        Assert.NotNull(llamada);
        Assert.Equal(herramienta, llamada!.Nombre);
        Assert.Equal(pais, llamada.Argumentos["country"]);
        Assert.Equal(anio, llamada.Argumentos["year"]);
    }

    [Theory]
    [InlineData("lista de países")]
    [InlineData("¿Qué países hay?")]
    public void Reconoce_la_lista_de_paises(string pregunta)
    {
        Assert.Equal(Herramientas.Paises, EnrutadorReglas.Enrutar(pregunta)?.Nombre);
    }

    [Theory]
    [InlineData("emisiones de Kenia")]               // falta el año
    [InlineData("emisiones de Francia en 2020")]     // país que no está en el dataset
    [InlineData("¿Qué país africano contaminaba más en 2020?")]
    [InlineData("hola")]
    [InlineData("")]
    public void Si_no_esta_seguro_deja_la_pregunta_a_la_IA(string pregunta)
    {
        Assert.Null(EnrutadorReglas.Enrutar(pregunta));
    }
}

public class EnrutadorLlmTests
{
    [Fact]
    public void Entiende_el_JSON_aunque_venga_con_texto_alrededor()
    {
        var llamada = EnrutadorLlm.Interpretar(
            "Claro: {\"name\": \"GetGdpPerCapita\", \"arguments\": {\"country\": \" Kenya \", \"year\": \"2019\"}} ¡listo!");

        Assert.NotNull(llamada);
        Assert.Equal(Herramientas.Pib, llamada!.Nombre);
        Assert.Equal("Kenya", llamada.Argumentos["country"]);
        Assert.Equal(2019, llamada.Argumentos["year"]);
    }

    [Theory]
    [InlineData("{\"name\": \"none\"}")]
    [InlineData("{\"name\": \"DropDatabase\", \"arguments\": {}}")]
    [InlineData("{\"name\": \"GetCpiaRating\", \"arguments\": {\"country\": \"Kenya\"}}")]
    [InlineData("no sé")]
    [InlineData("{roto")]
    public void Rechaza_respuestas_que_no_son_una_herramienta_valida(string texto)
    {
        Assert.Null(EnrutadorLlm.Interpretar(texto));
    }

    [Theory]
    [InlineData("Congo, Dem. Rep.", "Congo, Dem. Rep.")]
    [InlineData("Congo", "Congo, Rep.")]
    [InlineData("Egypt", "Egypt, Arab Rep.")]
    [InlineData("Marruecos", "Morocco")]
    [InlineData("sudan", "Sudan")]
    public void Lleva_el_pais_de_la_IA_al_nombre_del_dataset(string paisIa, string esperado)
    {
        var llamada = EnrutadorLlm.Interpretar($"{{\"name\": \"GetGdpPerCapita\", \"arguments\": {{\"country\": \"{paisIa}\", \"year\": 2020}}}}");
        Assert.Equal(esperado, llamada?.Argumentos["country"]);
    }

    [Fact]
    public void Rechaza_un_pais_que_no_esta_en_los_datos()
    {
        Assert.Null(EnrutadorLlm.Interpretar("{\"name\": \"GetGreenhouseGasEmission\", \"arguments\": {\"country\": \"Spain\", \"year\": 2010}}"));
    }

    [Fact]
    public void La_lista_de_paises_no_necesita_argumentos()
    {
        Assert.Equal(Herramientas.Paises, EnrutadorLlm.Interpretar("{\"name\": \"ListAllCountries\"}")?.Nombre);
    }
}
