namespace MyEmploylog.Pages;

public partial class LazerFichePage : ContentPage
{
	public LazerFichePage(string uri)
	{
		InitializeComponent();
		LazerFicheWebView.Source = uri;
	}

	async void OnBackClicked(object sender, EventArgs e)
	{
		await Navigation.PopAsync();
	}
	}
