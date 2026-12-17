using GreenHouseGas.Maui.ViewModels;

namespace GreenHouseGas.Maui.Views;

public partial class DetallePage : ContentPage
{
	private readonly DetalleViewModel _vm;
	private bool _cargado;

	public DetallePage(DetalleViewModel vm)
	{
		InitializeComponent();
		BindingContext = _vm = vm;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (_cargado) return;
		_cargado = true;
		await _vm.Cargar();
	}
}
