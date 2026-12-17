using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GreenHouseGas.Core.Models;
using GreenHouseGas.Maui.Models;
using GreenHouseGas.Maui.Services;
using System.Collections.ObjectModel;

namespace GreenHouseGas.Maui.ViewModels
{
    // Una fila de la lista del maestro
    public sealed class FilaEmision(GreenHouseGasEmission e)
    {
        public int Id { get; } = e.Id;
        public string Pais { get; } = e.CountryName;
        public string Serie { get; } = Series.NombreCorto(e.SeriesName);
        public string NombreSerie { get; } = e.SeriesName;

        // El último año con dato (en el CSV un 0 es que no hay dato)
        public string Resumen { get; } = e.YearlyEmissions
            .Where(y => y.Value != 0)
            .OrderByDescending(y => y.Year)
            .Select(y => $"{y.Year}: {y.Value.ToString("#,##0.##", Series.Es)} {Series.Buscar(e.SeriesName)?.Unidad}")
            .FirstOrDefault() ?? "Sin datos";
    }

    public partial class MaestroViewModel(ApiService api) : ObservableObject
    {
        // Carga progresiva: la lista enseña las filas de 25 en 25 según se baja
        private const int TamanoBloque = 25;
        private List<FilaEmision> _todas = new();
        private List<FilaEmision> _filtradas = new();
        private string _modo = "";

        public ObservableCollection<FilaEmision> Visibles { get; } = new();

        public IReadOnlyList<string> OpcionesSerie { get; } =
            new[] { "Todas las series" }.Concat(Series.Todas.Select(s => s.Corto)).ToList();

        [ObservableProperty] private string _busqueda = "";
        [ObservableProperty] private string _serieElegida = "Todas las series";
        [ObservableProperty] private string _estado = "";
        [ObservableProperty] private string _error = "";
        [ObservableProperty] private bool _ocupado;
        [ObservableProperty] private bool _hayMas;
        [ObservableProperty] private string _textoMas = "";

        partial void OnBusquedaChanged(string value) => Filtrar();
        partial void OnSerieElegidaChanged(string value) => Filtrar();

        [RelayCommand]
        public async Task Cargar()
        {
            if (Ocupado) return;
            Ocupado = true;
            Error = "";
            try
            {
                var datos = await api.ObtenerTodosAsync();
                _modo = await api.ObtenerModoAsync();
                _todas = datos.Select(d => new FilaEmision(d))
                              .OrderBy(f => f.Pais).ThenBy(f => f.Serie)
                              .ToList();
                Filtrar();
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

        private void Filtrar()
        {
            var texto = Busqueda.Trim();
            _filtradas = _todas
                .Where(f => texto.Length == 0 || f.Pais.Contains(texto, StringComparison.OrdinalIgnoreCase))
                .Where(f => SerieElegida == OpcionesSerie[0] || f.Serie == SerieElegida)
                .ToList();
            Visibles.Clear();
            CargarMas();
            ActualizarEstado();
        }

        private void ActualizarEstado() => Estado =
            _todas.Count == 0 ? $"No hay datos en {_modo}. Impórtalos desde Configuración."
            : _filtradas.Count == _todas.Count ? $"{_todas.Count} registros · persistencia: {_modo}"
            : $"{_filtradas.Count} de {_todas.Count} registros · persistencia: {_modo}";

        [RelayCommand]
        private void CargarMas()
        {
            foreach (var fila in _filtradas.Skip(Visibles.Count).Take(TamanoBloque))
                Visibles.Add(fila);
            var restantes = _filtradas.Count - Visibles.Count;
            HayMas = restantes > 0;
            TextoMas = $"Mostrar más ({restantes} restantes)";
        }

        [RelayCommand]
        private Task Nuevo() => Shell.Current.GoToAsync("detalle");

        [RelayCommand]
        private Task Editar(FilaEmision fila) => Shell.Current.GoToAsync($"detalle?id={fila.Id}");

        [RelayCommand]
        private async Task Borrar(FilaEmision fila)
        {
            bool confirmar = await Shell.Current.DisplayAlert("Borrar registro",
                $"¿Borrar «{fila.Serie}» de {fila.Pais}? No se puede deshacer.", "Borrar", "Cancelar");
            if (!confirmar) return;

            try
            {
                await api.BorrarAsync(fila.Id);
                _todas.Remove(fila);
                _filtradas.Remove(fila);
                Visibles.Remove(fila);
                ActualizarEstado();
            }
            catch (ApiException ex)
            {
                await Shell.Current.DisplayAlert("No se pudo borrar", ex.Message, "Aceptar");
            }
        }
    }
}
