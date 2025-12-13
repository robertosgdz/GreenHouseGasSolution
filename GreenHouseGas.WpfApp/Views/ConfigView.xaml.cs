using GreenHouseGas.WpfApp.Services;
using System.Windows;
using System.Windows.Controls;

namespace GreenHouseGas.WpfApp.Views
{
    public partial class ConfigView : UserControl
    {
        private readonly ApiClient _apiClient;

        // Le pasamos el ApiClient para que esta vista pueda hacer llamadas a la API
        public ConfigView(ApiClient apiClient)
        {
            InitializeComponent();
            _apiClient = apiClient;
        }

        private async void SetInMemoryButton_Click(object sender, RoutedEventArgs e)
        {
            await SetPersistenceMode("InMemory");
        }

        private async void SetMySqlButton_Click(object sender, RoutedEventArgs e)
        {
            await SetPersistenceMode("MySql");
        }

        private async void LoadDataButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Cargando datos del CSV en el backend...", "Procesando", MessageBoxButton.OK, MessageBoxImage.Information);
            var response = await _apiClient.LoadDataAsync();
            MessageBox.Show(response, "Resultado de la Carga", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async Task SetPersistenceMode(string mode)
        {
            MessageBox.Show($"Cambiando modo de persistencia a {mode}...", "Procesando", MessageBoxButton.OK, MessageBoxImage.Information);
            var response = await _apiClient.SetPersistenceModeAsync(mode);
            MessageBox.Show(response, "Resultado de la Configuración", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}