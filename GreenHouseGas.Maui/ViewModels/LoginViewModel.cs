using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GreenHouseGas.Maui.Services;

namespace GreenHouseGas.Maui.ViewModels
{
    public partial class LoginViewModel(ApiService api) : ObservableObject
    {
        [ObservableProperty] private string _direccion = ApiService.DireccionPorDefecto;
        [ObservableProperty] private string _usuario = "";
        [ObservableProperty] private string _clave = "";
        [ObservableProperty] private string _error = "";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EntrarCommand))]
        private bool _ocupado;

        private bool PuedeEntrar() => !Ocupado;

        [RelayCommand(CanExecute = nameof(PuedeEntrar))]
        private async Task Entrar()
        {
            // Validación de los campos antes de llamar a la API
            if (string.IsNullOrWhiteSpace(Usuario) || string.IsNullOrWhiteSpace(Clave))
            {
                Error = "Escribe el usuario y la contraseña.";
                return;
            }
            if (!Uri.TryCreate(Direccion.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
            {
                Error = "La dirección de la API no es válida (ejemplo: https://localhost:7265).";
                return;
            }

            Ocupado = true;
            Error = "";
            try
            {
                await api.IniciarSesionAsync(Direccion, Usuario.Trim(), Clave);
                Clave = "";
                await Shell.Current.GoToAsync("//datos");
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
    }
}
