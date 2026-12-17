using GreenHouseGas.Core.Models;
using GreenHouseGas.WpfApp.Services;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GreenHouseGas.WpfApp.Views
{
    public partial class MasterView : UserControl
    {
        private readonly ApiClient _apiClient;
        private List<GreenHouseGasEmission> _allEmissions;

        public static readonly RoutedEvent EditRequestEvent =
            EventManager.RegisterRoutedEvent("EditRequest", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MasterView));

        // --- CAMBIO 1: Añadir la definición del nuevo evento 'NewRequest' ---
        public static readonly RoutedEvent NewRequestEvent =
            EventManager.RegisterRoutedEvent("NewRequest", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MasterView));

        public event RoutedEventHandler EditRequest
        {
            add { AddHandler(EditRequestEvent, value); }
            remove { RemoveHandler(EditRequestEvent, value); }
        }

        // --- CAMBIO 2: Exponer el evento 'NewRequest' públicamente ---
        public event RoutedEventHandler NewRequest
        {
            add { AddHandler(NewRequestEvent, value); }
            remove { RemoveHandler(NewRequestEvent, value); }
        }

        public MasterView(ApiClient apiClient)
        {
            InitializeComponent();
            _apiClient = apiClient;
            _allEmissions = new List<GreenHouseGasEmission>();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        // --- CAMBIO 3: Añadir el manejador de clic para el nuevo botón ---
        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            // Lanza el evento hacia la MainWindow para que sepa que queremos crear un nuevo registro.
            RaiseEvent(new RoutedEventArgs(NewRequestEvent));
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedEmission = EmissionsDataGrid.SelectedItem as GreenHouseGasEmission;
            if (selectedEmission != null)
            {
                RaiseEvent(new RoutedEventArgs(EditRequestEvent, selectedEmission));
            }
            else
            {
                MessageBox.Show("Por favor, selecciona un registro para editar.");
            }
        }

        private async void DeleteByCountry_Click(object sender, RoutedEventArgs e)
        {
            // (Este método no tiene cambios)
            var selectedEmission = EmissionsDataGrid.SelectedItem as GreenHouseGasEmission;
            if (selectedEmission == null)
            {
                MessageBox.Show("Por favor, selecciona una fila para identificar el país a eliminar.", "Selección Requerida");
                return;
            }
            var countryToDelete = selectedEmission.CountryName;
            var result = MessageBox.Show($"¿Estás seguro de que quieres eliminar TODOS los registros del país '{countryToDelete}'?",
                                         "Confirmar Eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                var (success, message) = await _apiClient.DeleteEmissionsByCountryAsync(countryToDelete);
                MessageBox.Show(message, "Resultado de la Eliminación");
                if (success)
                {
                    await LoadDataAsync();
                }
            }
        }

        private async Task LoadDataAsync()
        {
            // (Este método no tiene cambios)
            this.IsEnabled = false;
            _allEmissions = await _apiClient.GetAllEmissionsAsync();
            EmissionsDataGrid.ItemsSource = _allEmissions;
            this.IsEnabled = true;
        }

        private async void DeleteById_Click(object sender, RoutedEventArgs e)
        {
            // 1. Recuperamos el botón que fue pulsado
            if (sender is not Button button) return;

            // 2. Obtenemos el objeto de datos vinculado a esa fila (DataContext)
            var emissionToDelete = button.DataContext as GreenHouseGas.Core.Models.GreenHouseGasEmission;

            if (emissionToDelete == null) return;

            // 3. Confirmación de seguridad
            var result = MessageBox.Show(
                $"¿Seguro que quieres borrar el registro ID {emissionToDelete.Id} de {emissionToDelete.CountryName}?",
                "Confirmar Eliminación",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                // 4. Llamada a la API (DeleteEmissionAsync ya lo tienes en tu ApiClient)
                bool success = await _apiClient.DeleteEmissionAsync(emissionToDelete.Id);

                if (success)
                {
                    MessageBox.Show("Registro eliminado correctamente.");
                    // 5. Recargamos la tabla para que desaparezca la fila
                    await LoadDataAsync();
                }
                else
                {
                    MessageBox.Show("Error al eliminar el registro.");
                }
            }
        }

    }
}