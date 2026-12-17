using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GreenHouseGas.Core.DTOs;
using GreenHouseGas.Core.Models;
using GreenHouseGas.Maui.Models;
using GreenHouseGas.Maui.Services;
using System.Collections.ObjectModel;

namespace GreenHouseGas.Maui.ViewModels
{
    // El valor de un año en el formulario
    public partial class FilaAnio : ObservableObject
    {
        public int Anio { get; init; }
        public int IdDato { get; init; }
        [ObservableProperty] private string _texto = "";
        [ObservableProperty] private string _error = "";
    }

    // Detalle: crea un registro nuevo o edita uno existente (si llega ?id=)
    public partial class DetalleViewModel(ApiService api) : ObservableObject, IQueryAttributable
    {
        private static readonly int[] AniosDataset = { 2018, 2019, 2020, 2021, 2022, 2023 };
        private int _id;

        public IReadOnlyList<Serie> OpcionesSerie => Series.Todas;
        public ObservableCollection<FilaAnio> Anios { get; } = new();

        [ObservableProperty] private string _titulo = "Nuevo registro";
        [ObservableProperty] private string _pais = "";
        [ObservableProperty] private Serie? _serie;
        [ObservableProperty] private string _errorPais = "";
        [ObservableProperty] private string _errorSerie = "";
        [ObservableProperty] private string _error = "";
        [ObservableProperty] private string _unidad = "";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
        private bool _ocupado;

        partial void OnSerieChanged(Serie? value) => Unidad = value == null ? "" : $"Valores en {value.Unidad}. Vacío = sin dato.";

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            _id = query.TryGetValue("id", out var id) && int.TryParse(id?.ToString(), out var n) ? n : 0;
        }

        public async Task Cargar()
        {
            Anios.Clear();
            if (_id == 0)
            {
                Titulo = "Nuevo registro";
                foreach (var anio in AniosDataset) Anios.Add(new FilaAnio { Anio = anio });
                return;
            }

            Titulo = "Editar registro";
            Ocupado = true;
            try
            {
                var registro = await api.ObtenerAsync(_id);
                Pais = registro.CountryName;
                Serie = Series.Buscar(registro.SeriesName);
                var anios = AniosDataset.Union(registro.YearlyEmissions.Select(y => y.Year)).OrderBy(a => a);
                foreach (var anio in anios)
                {
                    var dato = registro.YearlyEmissions.FirstOrDefault(y => y.Year == anio);
                    Anios.Add(new FilaAnio
                    {
                        Anio = anio,
                        IdDato = dato?.Id ?? 0,
                        Texto = dato == null || dato.Value == 0 ? "" : dato.Value.ToString("0.######", Series.Es)
                    });
                }
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            finally
            {
                Ocupado = false;
            }
        }

        private bool PuedeGuardar() => !Ocupado;

        [RelayCommand(CanExecute = nameof(PuedeGuardar))]
        private async Task Guardar()
        {
            if (!Validar(out var valores)) return;

            Ocupado = true;
            Error = "";
            try
            {
                if (_id == 0)
                {
                    await api.CrearAsync(new EmissionCreateDto
                    {
                        CountryName = Pais.Trim(),
                        SeriesName = Serie!.Nombre,
                        YearlyEmissions = valores.Select(v => new YearlyData { Year = v.Anio, Value = v.Valor }).ToList()
                    });
                }
                else
                {
                    await api.ActualizarAsync(new GreenHouseGasEmission
                    {
                        Id = _id,
                        CountryName = Pais.Trim(),
                        SeriesName = Serie!.Nombre,
                        YearlyEmissions = valores.Select(v => new YearlyData { Id = v.IdDato, Year = v.Anio, Value = v.Valor, EmissionRecordId = _id }).ToList()
                    });
                }
                await Shell.Current.GoToAsync("..");
            }
            catch (ApiException ex)
            {
                Error = ex.Message;
            }
            finally
            {
                Ocupado = false;
            }
        }

        [RelayCommand]
        private Task Cancelar() => Shell.Current.GoToAsync("..");

        // Comprueba cada campo y deja el error junto a él
        private bool Validar(out List<(int Anio, int IdDato, double Valor)> valores)
        {
            valores = new();
            bool ok = true;

            var pais = Pais.Trim();
            ErrorPais = pais.Length switch
            {
                0 => "El país es obligatorio.",
                < 2 => "El país debe tener al menos 2 letras.",
                > 60 => "El país no puede tener más de 60 caracteres.",
                _ => pais.Any(char.IsDigit) ? "El país no puede llevar números." : ""
            };
            ok &= ErrorPais == "";

            ErrorSerie = Serie == null ? "Elige una serie." : "";
            ok &= ErrorSerie == "";

            foreach (var fila in Anios)
            {
                fila.Error = "";
                if (string.IsNullOrWhiteSpace(fila.Texto))
                {
                    valores.Add((fila.Anio, fila.IdDato, 0)); // en el dataset, 0 = sin dato
                    continue;
                }
                if (!Series.LeerNumero(fila.Texto, out var valor))
                    fila.Error = "No es un número.";
                else if (Serie == Series.Todas[3] && (valor < 1 || valor > 6))
                    fila.Error = "La nota CPIA va de 1 a 6.";
                else if (Serie == Series.Todas[1] && valor < 0)
                    fila.Error = "El PIB no puede ser negativo.";
                else
                    valores.Add((fila.Anio, fila.IdDato, valor));
                ok &= fila.Error == "";
            }

            if (ok && valores.All(v => v.Valor == 0))
            {
                Error = "Escribe al menos un valor.";
                ok = false;
            }
            else if (!ok)
            {
                Error = "Revisa los campos marcados.";
            }
            else
            {
                Error = "";
            }
            return ok;
        }
    }
}
