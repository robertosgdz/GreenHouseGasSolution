using GreenHouseGas.WPF.Views;
using GreenHouseGas.WpfApp.Services;
using GreenHouseGas.WpfApp.Views; // Aquí están MasterView, ConfigView, McpView, DetailView
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GreenHouseGas.Core.Models; // Descomenta si necesitas 'GreenHouseGasEmission' directamente

namespace GreenHouseGas.WpfApp
{
    public partial class MainWindow : Window
    {
        // Propiedad pública para que todos accedan al cliente
        public ApiClient ApiClient { get; private set; }

        public MainWindow(ApiClient client)
        {
            InitializeComponent();
            ApiClient = client;
        }

        private void Salir_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // --- ABRIR MASTER VIEW ---
        private void AbrirMasterView_Click(object sender, RoutedEventArgs e)
        {
            // 1. Crear la vista pasando el cliente (usamos la propiedad 'ApiClient')
            var masterView = new MasterView(ApiClient);

            // 2. CONECTAR EVENTO: Nuevo Registro
            masterView.NewRequest += (s, args) =>
            {
                AbrirDetalle(null); // Null significa modo creación
            };

            // 3. CONECTAR EVENTO: Editar Registro
            masterView.EditRequest += (s, args) =>
            {
                // Verificamos si el evento trae el objeto a editar
                if (args is RoutedEventArgs routedArgs &&
                    routedArgs.OriginalSource is GreenHouseGas.Core.Models.GreenHouseGasEmission item)
                {
                    AbrirDetalle(item);
                }
            };

            // 4. Mostrar la vista en una pestaña
            AgregarPestana("Datos Maestros", masterView);
        }

        // --- ABRIR DETALLE (Helper) ---
        private void AbrirDetalle(GreenHouseGas.Core.Models.GreenHouseGasEmission? item)
{
    var detailView = new DetailView(ApiClient);

    if (item != null)
    {
        // MODO EDICIÓN
        detailView.CargarDatos(item); 
        AgregarPestana($"Editar: {item.CountryName}", detailView);
    }
    else
    {
        // MODO NUEVO
        // IMPORTANTE: Llamamos a CargarDatos pasando NULL para que se dispare la lógica de generación de años
        detailView.CargarDatos(null); 
        AgregarPestana("Nuevo Registro", detailView);
    }
}

        // --- ABRIR CONFIGURACIÓN ---
        private void AbrirConfigView_Click(object sender, RoutedEventArgs e)
        {
            // Instanciamos tu UserControl ConfigView pasándole el cliente
            var view = new ConfigView(ApiClient);
            AgregarPestana("Configuración", view);
        }

        // --- ABRIR MCP (CHAT) ---
        private void MenMcp_Click(object sender, RoutedEventArgs e)
        {
            // Evitamos duplicar la pestaña del chat
            foreach (TabItem item in MainTabControl.Items)
            {
                if (item.Header?.ToString()?.Contains("Chat MCP") == true)
                {
                    MainTabControl.SelectedItem = item;
                    return;
                }
            }
            // Si no existe, la creamos
            AgregarPestana("🤖 Chat MCP", new McpView(ApiClient));
        }

        // --- LÓGICA DE PESTAÑAS ---
        public void AgregarPestana(string titulo, object contenido)
        {
            // Si ya existe una pestaña con ese título exacto, la seleccionamos
            foreach (TabItem item in MainTabControl.Items)
            {
                if (item.Header.ToString() == titulo)
                {
                    MainTabControl.SelectedItem = item;
                    return;
                }
            }

            // Si no, creamos una nueva
            var tab = new TabItem { Header = titulo, Content = contenido };
            MainTabControl.Items.Add(tab);
            MainTabControl.SelectedItem = tab;
        }

        private void CloseTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            var tabItem = FindParent<TabItem>(btn);
            if (tabItem != null)
            {
                MainTabControl.Items.Remove(tabItem);
            }
        }

        private static T? FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject parentObject = VisualTreeHelper.GetParent(child);
            if (parentObject == null) return null;
            if (parentObject is T parent) return parent;
            return FindParent<T>(parentObject);
        }
    }
}
