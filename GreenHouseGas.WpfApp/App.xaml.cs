using System.Windows;

namespace GreenHouseGas.WpfApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Arrancamos manualmente por el Login
            var loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}
