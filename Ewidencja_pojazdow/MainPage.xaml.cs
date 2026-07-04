using Ewidencja_pojazdow.Pages;
using Ewidencja_pojazdow.Services;
using Ewidencja_pojazdow.Models;

namespace Ewidencja_pojazdow;

public partial class MainPage : ContentPage
{
    public MainPage()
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

        ListaWpisow.ItemsSource = service.PobierzWpisyDlaUzytkownika(user);
        LblKmMiesiac.Text = $"{service.SumaKmMiesiacDlaUzytkownika(user)} km";
        LblLiczbaWpisow.Text = service.LiczbaWpisowDlaUzytkownika(user).ToString();
    }

    private async void OnDodajWpisClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(DodajWpisPage));
    }

    private async void OnWpisSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not WpisEwidencji wpis)
        {
            return;
        }

        ListaWpisow.SelectedItem = null;

        if (!AuthService.Instance.CzyKsiegowa)
        {
            return;
        }

        await Shell.Current.GoToAsync($"{nameof(DodajWpisPage)}?wpisId={wpis.Id}");
    }

    private async void OnWylogujClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//DashboardPage");
    }
}
