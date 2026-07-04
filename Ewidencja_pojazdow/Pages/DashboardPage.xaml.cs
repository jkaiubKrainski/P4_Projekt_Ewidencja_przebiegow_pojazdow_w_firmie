using Ewidencja_pojazdow.Models;
using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class DashboardPage : ContentPage
{
    public DashboardPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        var user = AuthService.Instance.ZalogowanyUzytkownik;
        if (user is null)
        {
            _ = Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        LblWitaj.Text = $"Witaj, {user.ImieNazwisko}!";

        var isKsiegowa = AuthService.Instance.CzyKsiegowa;
        var isKierownik = AuthService.Instance.CzyKierownik;
        LogiPanel.IsVisible = isKsiegowa;
        KierownikPanel.IsVisible = isKierownik || isKsiegowa;
        PlanowaneTrasyPanel.IsVisible = user.Rola == RolaUzytkownika.Pracownik;
    }

    private async void OnPrzejazdyClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//MainPage");
    }

    private async void OnTankowanieClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(TankowanieListaPage));
    }

    private async void OnLogiClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(LogiAudytowePage));
    }

    private async void OnStatystykiClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(StatystykiPage));
    }

    private async void OnPlanowanieClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(PlanowanieTrasPage));
    }

    private async void OnPlanowaneTrasyClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(PlanowaneTrasyPage));
    }

    private async void OnProfilClicked(object? sender, EventArgs e)
    {
        var user = AuthService.Instance.ZalogowanyUzytkownik;
        if (user is not null && AuthService.Instance.CzyMozeWidziecWszystkieDane)
        {
            await Shell.Current.GoToAsync($"{nameof(ProfilPracownikaPage)}?pracownikLogin={user.Login}");
        }
    }

    private async void OnWylogujClicked(object? sender, EventArgs e)
    {
        AuthService.Instance.Wyloguj();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}
