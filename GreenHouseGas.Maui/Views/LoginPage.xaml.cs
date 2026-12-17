using GreenHouseGas.Maui.ViewModels;

namespace GreenHouseGas.Maui.Views;

public partial class LoginPage : ContentPage
{
	public LoginPage(LoginViewModel vm)
	{
		InitializeComponent();
		BindingContext = vm;
	}
}
