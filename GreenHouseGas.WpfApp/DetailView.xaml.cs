using GreenHouseGas.Core.Models;
using GreenHouseGas.WpfApp.Services;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GreenHouseGas.WpfApp.Views
{
    public partial class DetailView : UserControl
    {
        private readonly ApiClient _apiClient;
        private GreenHouseGasEmission _currentEmission;

        public DetailView(ApiClient client)
        {
            InitializeComponent();
            _apiClient = client;

            // Inicializar objeto vacío
            _currentEmission = new GreenHouseGasEmission
            {
                YearlyEmissions = new List<YearlyData>()
            };
        }

        public void CargarDatos(GreenHouseGasEmission? emission)
        {
            // Si viene nulo (desde el botón Nuevo), creamos uno nuevo
            if (emission == null)
            {
                _currentEmission = new GreenHouseGasEmission
                {
                    Id = 0,
                    CountryName = "",
                    SeriesName = "",
                    YearlyEmissions = new List<YearlyData>() // Lista vacía inicial
                };
            }
            else
            {
                _currentEmission = emission;
            }

            // 1. Mapear Campos de Texto
            IdTextBox.Text = _currentEmission.Id == 0 ? "(Nuevo)" : _currentEmission.Id.ToString();
            CountryNameTextBox.Text = _currentEmission.CountryName;

            // 2. Mapear ComboBox
            if (!string.IsNullOrEmpty(_currentEmission.SeriesName))
            {
                SeriesComboBox.Text = _currentEmission.SeriesName;
            }
            else
            {
                // Si es nuevo, seleccionamos el primero por defecto
                SeriesComboBox.SelectedIndex = 0;
            }

            // 3. LÓGICA DE AÑOS (AQUÍ ESTÁ LA CLAVE)
            // Si es NUEVO (Id=0) O si la lista está vacía -> Generamos los años
            if (_currentEmission.Id == 0 || _currentEmission.YearlyEmissions == null || _currentEmission.YearlyEmissions.Count == 0)
            {
                var listaGenerada = new List<YearlyData>();
                for (int year = 2018; year <= 2023; year++)
                {
                    listaGenerada.Add(new YearlyData
                    {
                        Year = year,
                        Value = 0,
                        // Importante: No ponemos ID, es nuevo
                    });
                }
                _currentEmission.YearlyEmissions = listaGenerada;
            }
            else
            {
                // Si es EDITAR, solo ordenamos
                _currentEmission.YearlyEmissions = _currentEmission.YearlyEmissions.OrderBy(y => y.Year).ToList();
            }

            // 4. ASIGNAR AL DATAGRID (AL FINAL)
            // Forzamos la actualización poniendo null primero (truco clásico de WPF)
            YearlyDataGrid.ItemsSource = null;
            YearlyDataGrid.ItemsSource = _currentEmission.YearlyEmissions;
        }


        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            SaveButton.IsEnabled = false;

            try
            {
                // Validar
                if (string.IsNullOrWhiteSpace(CountryNameTextBox.Text))
                {
                    MessageBox.Show("El nombre del país es obligatorio.");
                    SaveButton.IsEnabled = true;
                    return;
                }

                // 1. Recoger datos
                _currentEmission.CountryName = CountryNameTextBox.Text;

                // Leemos el texto seleccionado del ComboBox
                _currentEmission.SeriesName = SeriesComboBox.Text;

                bool success;

                if (_currentEmission.Id == 0)
                {
                    // Crear
                    var lista = new List<GreenHouseGasEmission> { _currentEmission };
                    success = await _apiClient.CreateEmissionSetAsync(lista);
                }
                else
                {
                    // Editar
                    success = await _apiClient.UpdateEmissionAsync(_currentEmission);
                }

                if (success)
                    MessageBox.Show("Datos guardados correctamente.", "Éxito");
                else
                    MessageBox.Show("Error al guardar.", "Error");
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                SaveButton.IsEnabled = true;
            }
        }
    }
}
