using GreenHouseGas.Maui.ViewModels;

namespace GreenHouseGas.Maui;

public partial class App : Application
{
	private readonly IServiceProvider _servicios;

	public App(IServiceProvider servicios)
	{
		InitializeComponent();
		_servicios = servicios;
	}

	// El menú se crea aquí, cuando los recursos (colores y estilos) ya están cargados
	protected override Window CreateWindow(IActivationState? activationState)
	{
		var ventana = new Window(_servicios.GetRequiredService<AppShell>())
		{
			Title = "Emisiones África", MinimumWidth = 420, MinimumHeight = 600
		};
		// Al cerrar la ventana se para también el servidor MCP del chat
		ventana.Destroying += async (_, _) => await _servicios.GetRequiredService<ChatViewModel>().DetenerAsync();
		return ventana;
	}
}
