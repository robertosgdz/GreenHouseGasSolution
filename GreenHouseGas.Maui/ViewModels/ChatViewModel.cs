using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GreenHouseGas.ChatMcp;
using GreenHouseGas.Maui.Services;
using System.Collections.ObjectModel;

namespace GreenHouseGas.Maui.ViewModels
{
    public enum TipoMensaje { Usuario, Respuesta, Aviso }

    public sealed class MensajeChat(TipoMensaje tipo, string texto, string detalle = "")
    {
        public string Texto { get; } = texto;
        public string Detalle { get; } = detalle;
        public bool TieneDetalle => Detalle.Length > 0;
        public bool EsAviso => tipo == TipoMensaje.Aviso;
        public bool EsBurbuja => tipo != TipoMensaje.Aviso;
        public LayoutOptions Alineacion => tipo == TipoMensaje.Usuario ? LayoutOptions.End : LayoutOptions.Start;
        public Color Fondo => tipo == TipoMensaje.Usuario ? Color.FromArgb("#DCF8C6") : Colors.White;
    }

    // Chat en lenguaje natural con el servidor MCP (primero reglas, después IA).
    // El servidor MCP es un programa que el cliente lanza en el mismo ordenador,
    // así que el chat funciona en Windows; en Android se explica.
    public partial class ChatViewModel(ApiService api) : ObservableObject
    {
        private ClienteChatMcp? _chat;

        public ObservableCollection<MensajeChat> Mensajes { get; } = new();
        public bool Disponible { get; } = OperatingSystem.IsWindows();

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EnviarCommand))]
        private string _pregunta = "";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EnviarCommand))]
        private bool _ocupado;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EnviarCommand))]
        private bool _conectado;

        public async Task IniciarAsync()
        {
            if (_chat != null || Ocupado) return;

            if (!Disponible)
            {
                if (Mensajes.Count == 0)
                    Mensajes.Add(new MensajeChat(TipoMensaje.Aviso,
                        "El chat MCP lanza el servidor MCP en el mismo equipo, así que solo está disponible en la versión de Windows."));
                return;
            }
            if (api.OpcionesChat is not { } opciones) return;

            Ocupado = true;
            var aviso = new MensajeChat(TipoMensaje.Aviso, "Iniciando el servidor MCP...");
            Mensajes.Add(aviso);
            var chat = new ClienteChatMcp(opciones);
            try
            {
                await chat.IniciarAsync();
                _chat = chat;
                Conectado = true;
                Mensajes.Remove(aviso);
                Mensajes.Add(new MensajeChat(TipoMensaje.Respuesta,
                    "¡Hola! Pregúntame por las emisiones, el PIB per cápita, la eficacia del gobierno o la nota CPIA de un país africano. " +
                    "Por ejemplo: «emisiones de Kenia en 2020» o «lista de países»."));
            }
            catch (Exception ex)
            {
                await chat.DisposeAsync();
                Mensajes.Add(new MensajeChat(TipoMensaje.Aviso, $"No se pudo iniciar el servidor MCP: {ex.Message}"));
            }
            finally
            {
                Ocupado = false;
            }
        }

        private bool PuedeEnviar() => Conectado && !Ocupado && !string.IsNullOrWhiteSpace(Pregunta);

        [RelayCommand(CanExecute = nameof(PuedeEnviar))]
        private async Task Enviar()
        {
            var texto = Pregunta.Trim();
            Pregunta = "";
            Mensajes.Add(new MensajeChat(TipoMensaje.Usuario, texto));
            Ocupado = true;
            try
            {
                var respuesta = await _chat!.PreguntarAsync(texto);
                var detalle = respuesta.Herramienta == null ? "" : $"{respuesta.Herramienta} · enrutador: {respuesta.Enrutador}";
                Mensajes.Add(new MensajeChat(TipoMensaje.Respuesta, respuesta.Texto, detalle));
            }
            catch (Exception ex)
            {
                Mensajes.Add(new MensajeChat(TipoMensaje.Aviso, $"Error: {ex.Message}"));
            }
            finally
            {
                Ocupado = false;
            }
        }

        // Al cerrar sesión se para el servidor MCP y se borra la conversación
        public async Task DetenerAsync()
        {
            if (_chat != null) await _chat.DisposeAsync();
            _chat = null;
            Conectado = false;
            Mensajes.Clear();
        }
    }
}
