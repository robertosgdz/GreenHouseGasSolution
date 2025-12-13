using GreenHouseGas.WPF.Services;
using System;
using System.Windows;
using System.Windows.Controls;

namespace GreenHouseGas.WPF.Views
{
    public partial class McpView : UserControl
    {
        private McpController _controller;

        public McpView()
        {
            InitializeComponent();
            _controller = new McpController();

            // Suscribirse a eventos y actualizar la UI (ListBox)
            _controller.OnLog += (s, msg) => Dispatcher.Invoke(() => ChatListBox.Items.Add($"[LOG] {msg}"));
            _controller.OnError += (s, msg) => Dispatcher.Invoke(() => ChatListBox.Items.Add($"[ERROR] {msg}"));
            _controller.OnResponse += (s, msg) => Dispatcher.Invoke(() => ChatListBox.Items.Add($"[IA] {msg}"));
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await _controller.InitializeAsync();
                ChatListBox.Items.Add("--- Sistema Conectado ---");
            }
            catch (Exception ex)
            {
                ChatListBox.Items.Add($"Error al conectar: {ex.Message}");
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            var text = InputTextBox.Text;
            if (string.IsNullOrWhiteSpace(text)) return;

            ChatListBox.Items.Add($"Tú: {text}");
            InputTextBox.Text = "";

            await _controller.ProcessQueryAsync(text);
        }
    }
}
