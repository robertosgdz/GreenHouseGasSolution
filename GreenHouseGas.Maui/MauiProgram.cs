using GreenHouseGas.Maui.Services;
using GreenHouseGas.Maui.ViewModels;
using GreenHouseGas.Maui.Views;
using Microsoft.Extensions.Logging;

namespace GreenHouseGas.Maui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Una sola conexión con la API y un solo chat para toda la app
		builder.Services.AddSingleton<ApiService>();
		builder.Services.AddSingleton<ChatViewModel>();
		builder.Services.AddSingleton<AppShell>();

		builder.Services.AddTransient<LoginViewModel>();
		builder.Services.AddTransient<MaestroViewModel>();
		builder.Services.AddTransient<DetalleViewModel>();
		builder.Services.AddTransient<ConfiguracionViewModel>();

		builder.Services.AddTransient<LoginPage>();
		builder.Services.AddTransient<MaestroPage>();
		builder.Services.AddTransient<DetallePage>();
		builder.Services.AddTransient<ConfiguracionPage>();
		builder.Services.AddTransient<ChatPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
