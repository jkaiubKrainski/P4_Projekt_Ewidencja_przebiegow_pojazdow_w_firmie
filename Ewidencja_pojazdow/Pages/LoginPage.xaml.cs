using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (AuthService.Instance.CzyZalogowany)
        {
            _ = Shell.Current.GoToAsync("//DashboardPage");
        }
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        var login = EntryLogin.Text?.Trim() ?? string.Empty;
        var haslo = EntryHaslo.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(haslo))
        {
            await DisplayAlertAsync("Blad", "Podaj login i haslo.", "OK");
            return;
        }

        var auth = AuthService.Instance;
        if (!auth.Zaloguj(login, haslo))
        {
            await DisplayAlertAsync("Blad", "Nieprawidlowy login lub haslo.", "OK");
            return;
        }

        await Shell.Current.GoToAsync("//DashboardPage");
    }
}
