using GreenHouseGas.Maui.Services;
using GreenHouseGas.Maui.ViewModels;
using GreenHouseGas.Maui.Views;

namespace GreenHouseGas.Maui;

public partial class AppShell : Shell
{
	private readonly ApiService _api;
	private readonly ChatViewModel _chat;

	public AppShell(ApiService api, ChatViewModel chat)
	{
		InitializeComponent();
		_api = api;
		_chat = chat;
		Routing.RegisterRoute("detalle", typeof(DetallePage));
	}

	private async void CerrarSesion_Clicked(object? sender, EventArgs e)
	{
		_api.CerrarSesion();
		await _chat.DetenerAsync();
		FlyoutIsPresented = false;
		await GoToAsync("//login");
	}
}
