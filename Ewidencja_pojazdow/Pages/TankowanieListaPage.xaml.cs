using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class TankowanieListaPage : ContentPage
{
    public TankowanieListaPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!AuthService.Instance.CzyZalogowany)
        {
            _ = Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        OdswiezDane();
    }

    private void OdswiezDane()
    {
        var service = EwidencjaService.Instance;
        var user = AuthService.Instance.ZalogowanyUzytkownik;
        if (user is null)
        {
            return;
        }

        ListaTankowania.ItemsSource = service.PobierzTankowaniaWidoczneDlaUzytkownika(user);
    }

    private async void OnDodajClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(TankowanieFormPage));
    }
}
