using GreenHouseGas.Maui.Services;
using GreenHouseGas.Maui.ViewModels;

namespace GreenHouseGas.Maui.Views;

public partial class ConfiguracionPage : ContentPage
{
	private readonly ConfiguracionViewModel _vm;
	private readonly ApiService _api;

	public ConfiguracionPage(ConfiguracionViewModel vm, ApiService api)
	{
		InitializeComponent();
		BindingContext = _vm = vm;
		_api = api;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (!_api.Conectado)
		{
			await Shell.Current.GoToAsync("//login");
			return;
		}
		await _vm.Cargar();
	}
}
