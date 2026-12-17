using GreenHouseGas.Maui.Services;
using GreenHouseGas.Maui.ViewModels;

namespace GreenHouseGas.Maui.Views;

public partial class MaestroPage : ContentPage
{
	private readonly MaestroViewModel _vm;
	private readonly ApiService _api;

	public MaestroPage(MaestroViewModel vm, ApiService api)
	{
		InitializeComponent();
		BindingContext = _vm = vm;
		_api = api;
	}

	// Se recarga cada vez que se vuelve a la lista (por ejemplo, después de editar)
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
