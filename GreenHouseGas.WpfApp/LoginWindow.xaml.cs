using System.Windows;
using GreenHouseGas.WpfApp.Services; // Asegúrate de tener tu ApiClient aquí

namespace GreenHouseGas.WpfApp
{
    public partial class LoginWindow : Window
    {
        private readonly ApiClient _apiClient;

        public LoginWindow()
        {
            InitializeComponent();
            // Ajusta la URL a tu API real
            _apiClient = new ApiClient("https://localhost:7265");
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            LoginButton.IsEnabled = false;
            StatusTextBlock.Text = "Verificando...";

            string user = UsernameTextBox.Text;
            string pass = PasswordBox.Password;

            bool success = await _apiClient.LoginAsync(user, pass);

            if (success)
            {
                // Login OK: Creamos MainWindow pasándole el cliente y cerramos Login
                var mainWindow = new MainWindow(_apiClient);
                mainWindow.Show();
                this.Close();
            }
            else
            {
                StatusTextBlock.Text = "Credenciales incorrectas.";
                LoginButton.IsEnabled = true;
            }
        }
    }
}
