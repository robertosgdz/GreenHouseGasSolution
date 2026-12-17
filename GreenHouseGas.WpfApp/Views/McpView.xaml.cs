using GreenHouseGas.ChatMcp;
using GreenHouseGas.WpfApp.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GreenHouseGas.WPF.Views
{
    public partial class McpView : UserControl
    {
        private readonly ApiClient _apiClient;
        private ClienteChatMcp? _chat;

        public McpView(ApiClient apiClient)
        {
            InitializeComponent();
            _apiClient = apiClient;
            InputTextBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) SendButton_Click(s, e); };
            Unloaded += async (s, e) => { if (_chat != null) await _chat.DisposeAsync(); _chat = null; };
        }

        private void Escribir(string linea)
        {
            ChatListBox.Items.Add(linea);
            ChatListBox.ScrollIntoView(linea);
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (_chat != null) return;
            if (_apiClient.OpcionesChat == null)
            {
                Escribir("Inicia sesión para usar el chat.");
                return;
            }

            SendButton.IsEnabled = false;
            _chat = new ClienteChatMcp(_apiClient.OpcionesChat);
            _chat.Registro += m => Dispatcher.Invoke(() => Escribir($"   · {m}"));
            try
            {
                await _chat.IniciarAsync();
                Escribir("Pregunta, por ejemplo: «emisiones de Kenia en 2020» o «¿cuál era el PIB de Marruecos en 2019?»");
                SendButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                Escribir($"No se pudo iniciar el chat: {ex.Message}");
                await _chat.DisposeAsync();
                _chat = null;
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            var texto = InputTextBox.Text.Trim();
            if (texto.Length == 0 || _chat == null || !SendButton.IsEnabled) return;

            Escribir($"Tú: {texto}");
            InputTextBox.Text = "";
            SendButton.IsEnabled = false;
            try
            {
                var respuesta = await _chat.PreguntarAsync(texto);
                Escribir($"IA: {respuesta.Texto}");
            }
            catch (Exception ex)
            {
                Escribir($"Error: {ex.Message}");
            }
            finally
            {
                SendButton.IsEnabled = true;
                InputTextBox.Focus();
            }
        }
    }
}
