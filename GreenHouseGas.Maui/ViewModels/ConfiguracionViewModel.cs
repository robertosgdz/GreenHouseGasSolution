using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GreenHouseGas.Maui.Services;

namespace GreenHouseGas.Maui.ViewModels
{
    // Configuración: sistema de persistencia de la API e importación del CSV
    public partial class ConfiguracionViewModel(ApiService api) : ObservableObject
    {
        [ObservableProperty] private string _modo = "?";
        [ObservableProperty] private string _mensaje = "";
        [ObservableProperty] private bool _esError;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(CambiarModoCommand), nameof(ImportarCommand))]
        private bool _ocupado;

        public string Direccion => api.Direccion;

        private bool Libre() => !Ocupado;

        public async Task Cargar()
        {
            await Ejecutar(async () => { Modo = await api.ObtenerModoAsync(); return ""; });
        }

        [RelayCommand(CanExecute = nameof(Libre))]
        private Task CambiarModo(string modo) => Ejecutar(async () =>
        {
            try
            {
                return await api.CambiarModoAsync(modo);
            }
            finally
            {
                // Tanto si cambia como si no (MySQL apagado), se enseña el modo real
                Modo = await api.ObtenerModoAsync();
            }
        });

        [RelayCommand(CanExecute = nameof(Libre))]
        private async Task Importar()
        {
            bool confirmar = await Shell.Current.DisplayAlert("Importar CSV",
                $"Se borrarán los datos de {Modo} y se cargarán los del CSV. ¿Continuar?", "Importar", "Cancelar");
            if (confirmar)
                await Ejecutar(api.CargarCsvAsync);
        }

        private async Task Ejecutar(Func<Task<string>> accion)
        {
            Ocupado = true;
            try
            {
                Mensaje = await accion();
                EsError = false;
            }
            catch (ApiException ex)
            {
                Mensaje = ex.Message;
                EsError = true;
            }
            finally
            {
                Ocupado = false;
            }
        }
    }
}
