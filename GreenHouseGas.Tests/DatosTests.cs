using GreenHouseGas.Core.Models;
using GreenHouseGas.Infrastructure.Persistence.Repositories;
using GreenHouseGas.Infrastructure.Services;
using GreenHouseGas.McpServer.Tools;

namespace GreenHouseGas.Tests;

public static class Datos
{
    public static string RutaCsv => Path.Combine(AppContext.BaseDirectory, "Data", "Green_House_Gas_Emission.csv");

    public static Task<IEnumerable<GreenHouseGasEmission>> CargarAsync() =>
        new CsvLoaderService().LoadEmissionsFromCsvAsync(RutaCsv);

    public static GreenHouseGasEmission Registro(string pais, string serie, params (int Anio, double Valor)[] valores) => new()
    {
        CountryName = pais,
        SeriesName = serie,
        YearlyEmissions = valores.Select(v => new YearlyData { Year = v.Anio, Value = v.Valor }).ToList()
    };
}

public class CsvLoaderTests
{
    [Fact]
    public async Task Carga_todas_las_filas_del_dataset()
    {
        var datos = (await Datos.CargarAsync()).ToList();

        Assert.Equal(220, datos.Count);
        Assert.Equal(55, datos.Select(d => d.CountryName).Distinct().Count());
        Assert.All(datos, d => Assert.Equal(6, d.YearlyEmissions.Count));
    }

    [Fact]
    public async Task Lee_los_decimales_con_coma()
    {
        var datos = await Datos.CargarAsync();
        var pib = datos.Single(d => d.CountryName == "Algeria" && d.SeriesName.StartsWith("GDP per capita"));

        Assert.Equal(4577.210292, pib.YearlyEmissions.Single(y => y.Year == 2018).Value, 6);
    }
}

[Collection("Memoria")]
public class InMemoryRepositoryTests
{
    [Fact]
    public async Task Crea_lee_actualiza_y_borra()
    {
        var repo = new InMemoryRepository();
        await repo.ClearAllAsync();

        var registro = Datos.Registro("Kenya", "GDP per capita", (2020, 100));
        await repo.AddAsync(registro);
        Assert.Equal(1, registro.Id);

        registro = Datos.Registro("Kenya", "GDP per capita", (2020, 150));
        registro.Id = 1;
        await repo.UpdateAsync(registro);
        Assert.Equal(150, (await repo.GetByIdAsync(1))!.YearlyEmissions.Single().Value);

        await repo.DeleteAsync(1);
        Assert.Null(await repo.GetByIdAsync(1));
        Assert.Empty(await repo.GetAllAsync());
    }
}

public class IndicadoresTests
{
    private static readonly List<GreenHouseGasEmission> Muestra = new()
    {
        Datos.Registro("South Sudan", "Total greenhouse gas emissions including LULUCF (Mt CO2e)", (2020, 25.5)),
        Datos.Registro("Sudan", "Total greenhouse gas emissions including LULUCF (Mt CO2e)", (2020, 123.456)),
        Datos.Registro("Kenya", "GDP per capita (current US$)", (2020, 1936.25)),
        Datos.Registro("Algeria", "CPIA quality of public administration rating (1=low to 6=high)", (2020, 0)),
    };

    [Fact]
    public void Busca_el_pais_exacto_antes_que_uno_que_lo_contiene()
    {
        var texto = Indicadores.Buscar(Muestra, "Sudan", 2020, Indicadores.Emisiones);

        Assert.Equal("Emisiones de gases de efecto invernadero de Sudan en 2020: 123,5 millones de toneladas de CO2 equivalente.", texto);
    }

    [Fact]
    public void Da_el_PIB_en_dolares()
    {
        Assert.Contains("1.936 dólares", Indicadores.Buscar(Muestra, "kenya", 2020, Indicadores.Pib));
    }

    [Fact]
    public void Un_cero_en_la_nota_CPIA_es_que_no_hay_dato()
    {
        Assert.StartsWith("No hay dato", Indicadores.Buscar(Muestra, "Algeria", 2020, Indicadores.Cpia));
    }

    [Fact]
    public void Un_cero_en_emisiones_es_que_no_hay_dato()
    {
        var datos = new[] { Datos.Registro("South Sudan", "Total greenhouse gas emissions including LULUCF (Mt CO2e)", (2020, 0)) };
        Assert.Equal("No hay dato de emisiones de gases de efecto invernadero para South Sudan en 2020.",
            Indicadores.Buscar(datos, "South Sudan", 2020, Indicadores.Emisiones));
    }

    [Fact]
    public void Un_cero_en_eficacia_del_gobierno_es_un_valor_real()
    {
        var datos = new[] { Datos.Registro("Ghana", "Government Effectiveness: Estimate", (2020, 0)) };
        Assert.StartsWith("Eficacia del gobierno de Ghana en 2020: 0,00", Indicadores.Buscar(datos, "Ghana", 2020, Indicadores.Gobierno));
    }

    [Theory]
    [InlineData("Francia", 2020)]
    [InlineData("Kenya", 1999)]
    public void Avisa_si_no_hay_datos(string pais, int anio)
    {
        Assert.StartsWith("No hay", Indicadores.Buscar(Muestra, pais, anio, Indicadores.Pib));
    }

    [Fact]
    public void Lista_los_paises_sin_repetir()
    {
        Assert.Equal("Países disponibles (4): Algeria, Kenya, South Sudan, Sudan", Indicadores.ListarPaises(Muestra));
    }
}
